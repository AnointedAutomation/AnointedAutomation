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
    /// Runs every built-in recipe over the synthetic fixtures and proves that the outputs match the expected
    /// files, the counts and currency totals balance, and repeat runs are identical.
    /// </summary>
    public sealed class RecipeFixtureTests
    {
        /// <summary>
        /// Proves that contact dedupe keeps the lowest id per group and reports the exact counts and rows.
        /// </summary>
        [Fact]
        public async Task ContactDedupe_MatchesFixtureAndCounts()
        {
            RecipeResult result = await PreviewAsync("contact-dedupe");
            AssertFixtureOutputs(result, "contact-dedupe");
            Assert.Equal(8L, result.Counts["total"]);
            Assert.Equal(4L, result.Counts["unique"]);
            Assert.Equal(3L, result.Counts["duplicates"]);
            Assert.Equal(2L, result.Counts["matchedByEmail"]);
            Assert.Equal(2L, result.Counts["matchedByPhone"]);
            Assert.Equal(1L, result.Counts["quarantine"]);
            Assert.Equal("C001", result.Outputs["unique"][0]["contactId"]);
            Assert.Equal("C002", result.Outputs["duplicates"][0]["contactId"]);
            Assert.Equal("C001", result.Outputs["duplicates"][0]["duplicateOf"]);
            Assert.Equal("email+phone", result.Outputs["duplicates"][0]["matchedBy"]);
        }

        /// <summary>
        /// Proves that the example run applies every fixture recipe, verifies the manifest and writes the expected files.
        /// </summary>
        [Fact]
        public async Task FixtureRecipes_ApplyVerifiesAndMatchesExpectedFiles()
        {
            string[] recipeIds = { "supplier-price-cleanup", "contact-dedupe", "invoice-payment-reconciliation", "monthly-sales-inventory-rollup" };
            string outputRoot = CreateTempDirectory();
            try
            {
                RecipeRunner runner = new RecipeRunner(RecipeLibrary.Load(RecipesDirectory()));
                for (int index = 0; index < recipeIds.Length; index++)
                {
                    string recipeId = recipeIds[index];
                    string outputDirectory = Path.Combine(outputRoot, recipeId);
                    RecipeRunRequest request = new RecipeRunRequest(recipeId, outputDirectory: outputDirectory);
                    RecipeRun preview = await runner.PreviewAsync(request, CancellationToken.None);
                    RecipeRun applied = await runner.ApplyAsync(request, new RecipeApproval(preview.Result, "fixture-test"), null, CancellationToken.None);
                    Assert.True(applied.Verified);
                    Assert.Empty(applied.VerificationIssues);
                    AssertFixtureOutputs(applied.Result, recipeId);
                    foreach (RecipeOutput output in applied.Result.Spec.Outputs)
                    {
                        string expectedPath = Path.Combine(FixturesDirectory(), "expected", recipeId, output.Id + "." + output.Kind);
                        string writtenPath = Path.Combine(outputDirectory, output.Id + "." + output.Kind);
                        Assert.Equal(await File.ReadAllTextAsync(expectedPath), await File.ReadAllTextAsync(writtenPath));
                    }
                }
            }
            finally
            {
                Directory.Delete(outputRoot, true);
            }
        }

        /// <summary>
        /// Proves that invoice reconciliation matches within the inclusive tolerance and balances each currency.
        /// </summary>
        [Fact]
        public async Task InvoiceReconciliation_MatchesFixtureAndCurrencyTotals()
        {
            RecipeResult result = await PreviewAsync("invoice-payment-reconciliation");
            AssertFixtureOutputs(result, "invoice-payment-reconciliation");
            Assert.Equal(5L, result.Counts["totalInvoices"]);
            Assert.Equal(5L, result.Counts["totalPayments"]);
            Assert.Equal(3L, result.Counts["matched"]);
            Assert.Equal(2L, result.Counts["unmatchedInvoices"]);
            Assert.Equal(2L, result.Counts["unmatchedPayments"]);
            Assert.Equal(0L, result.Counts["ambiguousMatches"]);
            Assert.Equal(0L, result.Counts["invalidInvoices"]);
            Assert.Equal(0L, result.Counts["invalidPayments"]);
            Assert.Equal(3L, result.Counts["currencyCount"]);
            Assert.Equal("INV-1002", result.Outputs["matched"][1]["invoiceId"]);
            Assert.Equal("-0.01", result.Outputs["matched"][1]["difference"]);
            Assert.Equal("PAY-3", result.Outputs["unmatchedPayments"][0]["paymentId"]);
            Assert.Equal("no-matching-invoice", result.Outputs["unmatchedPayments"][0]["reason"]);
            Assert.Equal("PAY-5", result.Outputs["unmatchedPayments"][1]["paymentId"]);
            Assert.Equal("invoice-not-found", result.Outputs["unmatchedPayments"][1]["reason"]);
            IReadOnlyDictionary<string, object?> usd = result.Outputs["totals"][2];
            Assert.Equal("USD", usd["currency"]);
            Assert.Equal("245.50", usd["invoiceTotal"]);
            Assert.Equal("250.50", usd["paymentTotal"]);
            Assert.Equal("195.50", usd["matchedInvoiceTotal"]);
            Assert.Equal("195.50", usd["matchedPaymentTotal"]);
            Assert.Equal("50.00", usd["unmatchedInvoiceTotal"]);
            Assert.Equal("55.00", usd["unmatchedPaymentTotal"]);
        }

        /// <summary>
        /// Proves that the monthly rollup filters incremental runs by the saved watermark and reports the skipped sales.
        /// </summary>
        [Fact]
        public async Task MonthlyRollup_IncrementalRun_SkipsSalesAtOrBeforeWatermark()
        {
            string root = CreateTempDirectory();
            try
            {
                string statePath = Path.Combine(root, "state.json");
                string outputDirectory = Path.Combine(root, "output");
                RecipeRunner runner = new RecipeRunner(RecipeLibrary.Load(RecipesDirectory()));
                RecipeRunRequest applyRequest = new RecipeRunRequest(
                    "monthly-sales-inventory-rollup",
                    outputDirectory: outputDirectory,
                    incremental: true,
                    incrementalStatePath: statePath);
                RecipeRun preview = await runner.PreviewAsync(applyRequest, CancellationToken.None);
                Assert.False(preview.Result.IsIncremental);
                RecipeRun applied = await runner.ApplyAsync(applyRequest, new RecipeApproval(preview.Result, "fixture-test"), null, CancellationToken.None);
                Assert.True(applied.Verified);
                Assert.True(File.Exists(statePath));
                Assert.Equal("2026-02-02T00:00:00.0000000+00:00", applied.Result.Watermark);
                RecipeRun incremental = await runner.PreviewAsync(applyRequest, CancellationToken.None);
                Assert.True(incremental.Result.IsIncremental);
                Assert.Equal(applied.Result.Watermark, incremental.Result.SinceUtc);
                Assert.Equal(4L, incremental.Result.Counts["skippedSales"]);
                Assert.Equal(0L, incremental.Result.Counts["validSales"]);
                Assert.Equal(0L, incremental.Result.Counts["rolledUpRows"]);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Proves that the monthly rollup produces the fixture rows, counts and sorted currency totals.
        /// </summary>
        [Fact]
        public async Task MonthlyRollup_MatchesFixtureAndCurrencyTotals()
        {
            RecipeResult result = await PreviewAsync("monthly-sales-inventory-rollup");
            AssertFixtureOutputs(result, "monthly-sales-inventory-rollup");
            Assert.Equal(6L, result.Counts["totalSales"]);
            Assert.Equal(4L, result.Counts["validSales"]);
            Assert.Equal(2L, result.Counts["invalidSales"]);
            Assert.Equal(0L, result.Counts["skippedSales"]);
            Assert.Equal(3L, result.Counts["rolledUpRows"]);
            Assert.Equal(8L, result.Counts["totalUnits"]);
            Assert.Equal(2L, result.Counts["currencyCount"]);
            Assert.Equal(3L, result.Counts["totalInventory"]);
            Assert.Equal(3L, result.Counts["inventoryItems"]);
            Assert.Equal(2L, result.Counts["lowStockItems"]);
            Assert.Equal(0L, result.Counts["invalidInventory"]);
            Assert.Equal("EUR", result.Outputs["currencyTotals"][0]["currency"]);
            Assert.Equal("75.00", result.Outputs["currencyTotals"][0]["revenue"]);
            Assert.Equal("USD", result.Outputs["currencyTotals"][1]["currency"]);
            Assert.Equal("50.00", result.Outputs["currencyTotals"][1]["revenue"]);
            Assert.Equal("2026-02-02T00:00:00.0000000+00:00", result.Watermark);
        }

        /// <summary>
        /// Proves that repeat previews of every fixture recipe produce the same plan, manifest and output rows.
        /// </summary>
        [Fact]
        public async Task Preview_RepeatRuns_AreIdenticalForEveryRecipe()
        {
            string[] recipeIds = { "supplier-price-cleanup", "contact-dedupe", "invoice-payment-reconciliation", "monthly-sales-inventory-rollup" };
            RecipeRunner runner = new RecipeRunner(RecipeLibrary.Load(RecipesDirectory()));
            for (int index = 0; index < recipeIds.Length; index++)
            {
                string recipeId = recipeIds[index];
                RecipeRunRequest request = new RecipeRunRequest(recipeId);
                RecipeRun first = await runner.PreviewAsync(request, CancellationToken.None);
                RecipeRun second = await runner.PreviewAsync(request, CancellationToken.None);
                Assert.Equal(first.Result.PlanFingerprint, second.Result.PlanFingerprint);
                Assert.Equal(first.Manifest.ManifestHash, second.Manifest.ManifestHash);
                Assert.Equal(first.Result.Outputs.Count, second.Result.Outputs.Count);
                foreach (RecipeOutput output in first.Result.Spec.Outputs)
                {
                    Table firstTable = Table.FromRows(output.Columns, first.Result.Outputs[output.Id]);
                    Table secondTable = Table.FromRows(output.Columns, second.Result.Outputs[output.Id]);
                    Assert.Equal(firstTable.ToCsv(), secondTable.ToCsv());
                }
            }
        }

        /// <summary>
        /// Proves that supplier cleanup quarantines invalid rows and separates tolerance discrepancies from new SKUs.
        /// </summary>
        [Fact]
        public async Task SupplierCleanup_MatchesFixtureAndCounts()
        {
            RecipeResult result = await PreviewAsync("supplier-price-cleanup");
            AssertFixtureOutputs(result, "supplier-price-cleanup");
            Assert.Equal(8L, result.Counts["total"]);
            Assert.Equal(2L, result.Counts["clean"]);
            Assert.Equal(2L, result.Counts["discrepancy"]);
            Assert.Equal(4L, result.Counts["quarantine"]);
            Assert.Equal(2L, result.Counts["withinTolerance"]);
            Assert.Equal(2L, result.Counts["priceChanged"]);
            Assert.Equal(1L, result.Counts["newSku"]);
            Assert.Equal(1L, result.Counts["invalidPrice"]);
            Assert.Equal(1L, result.Counts["unknownCurrency"]);
            Assert.Equal(1L, result.Counts["duplicateSku"]);
            Assert.Equal(1L, result.Counts["missingSku"]);
            Assert.Equal("SKU-002", result.Outputs["clean"][1]["sku"]);
            Assert.Equal("4.17", result.Outputs["clean"][1]["changePercent"]);
            Assert.Equal("SKU-003", result.Outputs["discrepancies"][0]["sku"]);
            Assert.Equal("price-outside-tolerance", result.Outputs["discrepancies"][0]["reason"]);
            Assert.Equal("SKU-004", result.Outputs["discrepancies"][1]["sku"]);
            Assert.Equal("new-sku", result.Outputs["discrepancies"][1]["reason"]);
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

        private static Task<RecipeResult> PreviewAsync(string recipeId)
        {
            RecipeRunner runner = new RecipeRunner(RecipeLibrary.Load(RecipesDirectory()));
            return PreviewAsync(runner, recipeId);
        }

        private static async Task<RecipeResult> PreviewAsync(RecipeRunner runner, string recipeId)
        {
            RecipeRun run = await runner.PreviewAsync(new RecipeRunRequest(recipeId), CancellationToken.None);
            return run.Result;
        }

        private static string RecipesDirectory()
        {
            return Path.Combine(FixturesDirectory(), "recipes");
        }
    }
}
