// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.ETL.Recipes.Tests
{
    /// <summary>
    /// Proves the monthly sales and inventory rollup recipe against the synthetic two-channel fixtures, exact
    /// approval, repeat-run determinism and the incremental overlap window.
    /// </summary>
    public sealed class MonthlySalesInventoryRollupTests
    {

        private const string RecipeId = "monthly-sales-inventory-rollup";

        /// <summary>
        /// Proves that an incremental run picks up a late order in an already reported month through the overlap
        /// window without double counting the seen overlap rows, skips a row older than the window, and that a
        /// repeat incremental run writes identical reports.
        /// </summary>
        [Fact]
        public async Task IncrementalApply_LateOrderInReportedMonth_AddedOnceAndRepeatIdentical()
        {
            string root = CreateTempDirectory();
            try
            {
                string statePath = Path.Combine(root, "state.json");
                string firstOutput = Path.Combine(root, "first");
                string secondOutput = Path.Combine(root, "second");
                string thirdOutput = Path.Combine(root, "third");
                RecipeRunner runner = new RecipeRunner(RecipeLibrary.Load(RecipesDirectory()));
                RecipeRunRequest firstRequest = new RecipeRunRequest(
                    RecipeId,
                    outputDirectory: firstOutput,
                    incremental: true,
                    incrementalStatePath: statePath);
                RecipeRun firstPreview = await runner.PreviewAsync(firstRequest, CancellationToken.None);
                RecipeRun firstApplied = await runner.ApplyAsync(firstRequest, new RecipeApproval(firstPreview.Result, "operator"), null, CancellationToken.None);
                Assert.True(firstApplied.Verified);
                Assert.True(File.Exists(statePath));

                string lateSalesPath = Path.Combine(root, "channel-a-sales-late.csv");
                string originalSales = await File.ReadAllTextAsync(Path.Combine(FixturesDirectory(), "inputs", "channel-a-sales.csv"));
                string lateSales = originalSales +
                    "A7,2026-01-28,SKU-001,1,10.00,sale\n" +
                    "A0,2025-12-01,SKU-001,4,10.00,sale\n";
                await File.WriteAllTextAsync(lateSalesPath, lateSales);
                Dictionary<string, string> inputPaths = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["sales-channel-a"] = lateSalesPath
                };
                RecipeRunRequest secondRequest = new RecipeRunRequest(
                    RecipeId,
                    inputPaths: inputPaths,
                    outputDirectory: secondOutput,
                    incremental: true,
                    incrementalStatePath: statePath);
                RecipeRun secondPreview = await runner.PreviewAsync(secondRequest, CancellationToken.None);
                Assert.Equal(1L, secondPreview.Result.Counts["skippedOutsideWindow"]);
                Assert.Equal("6", secondPreview.Result.Outputs["rollup"][0]["unitsSold"]);
                Assert.Equal("62.00", secondPreview.Result.Outputs["rollup"][0]["revenue"]);
                Assert.Equal("40.00", secondPreview.Result.Outputs["rollup"][0]["netRevenue"]);
                RecipeRun secondApplied = await runner.ApplyAsync(secondRequest, new RecipeApproval(secondPreview.Result, "operator"), null, CancellationToken.None);
                Assert.True(secondApplied.Verified);

                RecipeRunRequest thirdRequest = new RecipeRunRequest(
                    RecipeId,
                    inputPaths: inputPaths,
                    outputDirectory: thirdOutput,
                    incremental: true,
                    incrementalStatePath: statePath);
                RecipeRun thirdPreview = await runner.PreviewAsync(thirdRequest, CancellationToken.None);
                RecipeRun thirdApplied = await runner.ApplyAsync(thirdRequest, new RecipeApproval(thirdPreview.Result, "operator"), null, CancellationToken.None);
                Assert.True(thirdApplied.Verified);
                foreach (RecipeOutput output in thirdApplied.Result.Spec.Outputs)
                {
                    string secondPath = Path.Combine(secondOutput, output.Id + "." + output.Kind);
                    string thirdPath = Path.Combine(thirdOutput, output.Id + "." + output.Kind);
                    Assert.Equal(await File.ReadAllTextAsync(secondPath), await File.ReadAllTextAsync(thirdPath));
                }
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Proves that two channels with overlapping and channel-only products roll up to the exact expected figures,
        /// map mismatched channel SKUs to one product key, and flag missing channels, stock disagreements and invalid rows.
        /// </summary>
        [Fact]
        public async Task Preview_FixtureChannels_RollUpToExactExpectedFigures()
        {
            RecipeRunner runner = new RecipeRunner(RecipeLibrary.Load(RecipesDirectory()));
            RecipeRun preview = await runner.PreviewAsync(new RecipeRunRequest(RecipeId), CancellationToken.None);
            AssertFixtureOutputs(preview.Result, RecipeId);
            Assert.Equal(12L, preview.Result.Counts["totalSales"]);
            Assert.Equal(9L, preview.Result.Counts["validSales"]);
            Assert.Equal(3L, preview.Result.Counts["invalidSales"]);
            Assert.Equal(5L, preview.Result.Counts["rolledUpRows"]);
            Assert.Equal(6L, preview.Result.Counts["stockRows"]);
            Assert.Equal(2L, preview.Result.Counts["missingChannelFlags"]);
            Assert.Equal(1L, preview.Result.Counts["stockDisagreementFlags"]);
            Assert.Equal(3L, preview.Result.Counts["quarantineRows"]);
            Assert.Equal("2026-01", preview.Result.Outputs["rollup"][0]["period"]);
            Assert.Equal("SKU-001", preview.Result.Outputs["rollup"][0]["productKey"]);
            Assert.Equal("5", preview.Result.Outputs["rollup"][0]["unitsSold"]);
            Assert.Equal("52.00", preview.Result.Outputs["rollup"][0]["revenue"]);
            Assert.Equal("2", preview.Result.Outputs["rollup"][0]["refundUnits"]);
            Assert.Equal("22.00", preview.Result.Outputs["rollup"][0]["refunds"]);
            Assert.Equal("30.00", preview.Result.Outputs["rollup"][0]["netRevenue"]);
        }

        /// <summary>
        /// Proves that a repeat preview of unchanged inputs gives identical rows, counts and manifest.
        /// </summary>
        [Fact]
        public async Task Preview_RepeatRun_IsIdentical()
        {
            RecipeRunner runner = new RecipeRunner(RecipeLibrary.Load(RecipesDirectory()));
            RecipeRun first = await runner.PreviewAsync(new RecipeRunRequest(RecipeId), CancellationToken.None);
            RecipeRun second = await runner.PreviewAsync(new RecipeRunRequest(RecipeId), CancellationToken.None);
            Assert.Equal(first.Result.PlanFingerprint, second.Result.PlanFingerprint);
            Assert.Equal(first.Manifest.ManifestHash, second.Manifest.ManifestHash);
            Assert.Equal(first.Result.Counts.Count, second.Result.Counts.Count);
            foreach (RecipeOutput output in first.Result.Spec.Outputs)
            {
                Assert.Equal(
                    Table.FromRows(output.Columns, first.Result.Outputs[output.Id]).ToCsv(),
                    Table.FromRows(output.Columns, second.Result.Outputs[output.Id]).ToCsv());
            }
        }

        /// <summary>
        /// Proves that preview and dry-run write no files, apply without an approval throws, and apply with the exact
        /// approval writes every output and verifies the manifest.
        /// </summary>
        [Fact]
        public async Task Runner_PreviewDryRunAndApply_EnforcesApprovalAndWritesExpectedFiles()
        {
            string root = CreateTempDirectory();
            try
            {
                string outputDirectory = Path.Combine(root, "out");
                RecipeRunner runner = new RecipeRunner(RecipeLibrary.Load(RecipesDirectory()));
                RecipeRunRequest request = new RecipeRunRequest(RecipeId, outputDirectory: outputDirectory);
                RecipeRun preview = await runner.PreviewAsync(request, CancellationToken.None);
                Assert.False(Directory.Exists(outputDirectory));
                RecipeRun dryRun = await runner.DryRunAsync(request, CancellationToken.None);
                Assert.False(dryRun.Verified);
                Assert.False(Directory.Exists(outputDirectory));
                await Assert.ThrowsAsync<RecipeApprovalException>(
                    () => runner.ApplyAsync(request, null, null, CancellationToken.None));
                RecipeRun applied = await runner.ApplyAsync(request, new RecipeApproval(preview.Result, "operator"), null, CancellationToken.None);
                Assert.True(applied.Verified);
                Assert.Empty(applied.VerificationIssues);
                foreach (RecipeOutput output in preview.Result.Spec.Outputs)
                {
                    string expectedPath = Path.Combine(FixturesDirectory(), "expected", RecipeId, output.Id + "." + output.Kind);
                    string writtenPath = Path.Combine(outputDirectory, output.Id + "." + output.Kind);
                    Assert.Equal(await File.ReadAllTextAsync(expectedPath), await File.ReadAllTextAsync(writtenPath));
                }
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        private static void AssertFixtureOutputs(RecipeResult result, string recipeId)
        {
            foreach (RecipeOutput output in result.Spec.Outputs)
            {
                Table actual = Table.FromRows(output.Columns, result.Outputs[output.Id]);
                string expectedPath = Path.Combine(FixturesDirectory(), "expected", recipeId, output.Id + "." + output.Kind);
                Assert.True(File.Exists(expectedPath), "Missing expected fixture " + expectedPath);
                Assert.Equal(File.ReadAllText(expectedPath), actual.ToCsv());
            }
        }

        private static string CreateTempDirectory()
        {
            string path = Path.Combine(Path.GetTempPath(), "anointed-etl-recipes-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }

        private static string FixturesDirectory()
        {
            string? directory = AppContext.BaseDirectory;
            while (directory != null && !Directory.Exists(Path.Combine(directory, "fixtures", "etl-recipes")))
            {
                directory = Path.GetDirectoryName(directory);
            }

            if (directory == null)
            {
                throw new InvalidOperationException("The fixtures/etl-recipes directory was not found above the test output directory.");
            }

            return Path.Combine(directory, "fixtures", "etl-recipes");
        }

        private static string RecipesDirectory()
        {
            return Path.Combine(FixturesDirectory(), "recipes");
        }
    }
}
