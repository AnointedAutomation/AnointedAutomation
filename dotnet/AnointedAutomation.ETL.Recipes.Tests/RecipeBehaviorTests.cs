// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.ETL.Recipes.Tests
{
    /// <summary>
    /// Covers recipe behavior that the fixture outputs do not exercise: duplicate sale ids, and grants that
    /// allow incremental runs over fresh input data without overwriting the full outputs.
    /// </summary>
    public sealed class RecipeBehaviorTests
    {
        /// <summary>
        /// Proves that a duplicate which only links through another contact is reported as linked, not as a
        /// direct match to the survivor.
        /// </summary>
        [Fact]
        public async Task ContactDedupe_LinkedDuplicateUsesLinkingContact()
        {
            string root = TestPaths.CreateTempDirectory();
            try
            {
                string contactsPath = Path.Combine(root, "contacts.csv");
                await File.WriteAllTextAsync(
                    contactsPath,
                    "contactId,email,phone,firstName,lastName\n"
                    + "C001,a@example.com,111,A,A\n"
                    + "C002,a@example.com,222,B,B\n"
                    + "C003,b@example.com,222,C,C\n");

                RecipeRunner runner = new RecipeRunner(RecipeLibrary.Load(TestPaths.RecipesDirectory()));
                RecipeRun preview = await runner.PreviewAsync(
                    new RecipeRunRequest(
                        "contact-dedupe",
                        inputPaths: new Dictionary<string, string> { ["contacts"] = contactsPath }),
                    CancellationToken.None);

                Assert.Equal(1L, preview.Result.Counts["linked"]);
                Assert.Equal(0L, preview.Result.Counts["matchedByPhone"]);
                Assert.Equal(1L, preview.Result.Counts["matchedByEmail"]);
                IReadOnlyDictionary<string, object?> linked = preview.Result.Outputs["duplicates"]
                    .Single(row => string.Equals(Text(row, "contactId"), "C003", StringComparison.Ordinal));
                Assert.Equal("linked", Text(linked, "matchedBy"));
                Assert.Equal("C002", Text(linked, "linkedTo"));
                Assert.Equal("C001", Text(linked, "duplicateOf"));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Proves that a grant issued for a full run covers a later incremental run with new input rows, and that
        /// the incremental apply writes beside the full outputs instead of replacing them with an empty file.
        /// </summary>
        [Fact]
        public async Task Grant_AllowsIncrementalRunWithNewInputAndKeepsFullOutputs()
        {
            (string root, string salesPath, string inventoryPath, string outputDirectory, string statePath) = CreateMonthlyFixture();

            try
            {
                RecipeRunner runner = new RecipeRunner(RecipeLibrary.Load(TestPaths.RecipesDirectory()));
                RecipeRunRequest fullRequest = new RecipeRunRequest(
                    "monthly-sales-inventory-rollup",
                    outputDirectory: outputDirectory,
                    incremental: true,
                    incrementalStatePath: statePath,
                    inputPaths: new Dictionary<string, string>
                    {
                        ["sales"] = salesPath,
                        ["inventoryInput"] = inventoryPath
                    });
                RecipeRun fullPreview = await runner.PreviewAsync(fullRequest, CancellationToken.None);
                RecipeGrant grant = new RecipeGrant(fullPreview.Result, "operator", DateTimeOffset.UtcNow.AddHours(1), 5, 10000);
                RecipeRun fullApplied = await runner.ApplyAsync(fullRequest, null, grant, CancellationToken.None);
                Assert.True(fullApplied.Verified);
                string fullSales = Path.Combine(outputDirectory, "salesBySku.csv");
                Assert.Equal(3L, CountDataLines(fullSales));

                await File.AppendAllTextAsync(
                    salesPath,
                    "S7,2026-03-05,SKU-004,USD,2,7.00\n");

                RecipeRunRequest incrementalRequest = new RecipeRunRequest(
                    "monthly-sales-inventory-rollup",
                    outputDirectory: outputDirectory,
                    incremental: true,
                    incrementalStatePath: statePath,
                    inputPaths: new Dictionary<string, string>
                    {
                        ["sales"] = salesPath,
                        ["inventoryInput"] = inventoryPath
                    });
                RecipeRun incrementalPreview = await runner.PreviewAsync(incrementalRequest, CancellationToken.None);
                Assert.True(incrementalPreview.Result.IsIncremental);
                Assert.Equal(1L, incrementalPreview.Result.Counts["validSales"]);
                Assert.Equal(1L, incrementalPreview.Result.Counts["rolledUpRows"]);

                RecipeRun incrementalApplied = await runner.ApplyAsync(incrementalRequest, null, grant, CancellationToken.None);
                Assert.True(incrementalApplied.Verified);
                Assert.Equal(3L, CountDataLines(fullSales));
                Assert.Contains("2026-02", await File.ReadAllTextAsync(fullSales));
                string incrementalSales = fullSales + ".incremental";
                Assert.True(File.Exists(incrementalSales));
                Assert.Contains("2026-03", await File.ReadAllTextAsync(incrementalSales));
                Assert.Contains("SKU-004", await File.ReadAllTextAsync(incrementalSales));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Proves that a changed parameter set falls back to a full run instead of failing on stale incremental state.
        /// </summary>
        [Fact]
        public async Task Incremental_Preview_WithChangedParameters_FallsBackToFull()
        {
            (string root, string salesPath, string inventoryPath, string outputDirectory, string statePath) = CreateMonthlyFixture();

            try
            {
                RecipeRunner runner = new RecipeRunner(RecipeLibrary.Load(TestPaths.RecipesDirectory()));
                RecipeRunRequest initialRequest = new RecipeRunRequest(
                    "monthly-sales-inventory-rollup",
                    outputDirectory: outputDirectory,
                    incremental: true,
                    incrementalStatePath: statePath,
                    inputPaths: new Dictionary<string, string>
                    {
                        ["sales"] = salesPath,
                        ["inventoryInput"] = inventoryPath
                    });
                RecipeRun initialPreview = await runner.PreviewAsync(initialRequest, CancellationToken.None);
                Assert.False(initialPreview.Result.IsIncremental);
                RecipeRun initialApplied = await runner.ApplyAsync(
                    initialRequest,
                    new RecipeApproval(initialPreview.Result, "operator"),
                    null,
                    CancellationToken.None);
                Assert.True(initialApplied.Verified);

                RecipeRunRequest changedRequest = new RecipeRunRequest(
                    "monthly-sales-inventory-rollup",
                    outputDirectory: outputDirectory,
                    incremental: true,
                    incrementalStatePath: statePath,
                    parameters: new Dictionary<string, string>(StringComparer.Ordinal) { ["lowStockThreshold"] = "10" },
                    inputPaths: new Dictionary<string, string>
                    {
                        ["sales"] = salesPath,
                        ["inventoryInput"] = inventoryPath
                    });
                RecipeRun changedPreview = await runner.PreviewAsync(changedRequest, CancellationToken.None);
                Assert.False(changedPreview.Result.IsIncremental);
                Assert.Equal(4L, changedPreview.Result.Counts["validSales"]);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Proves that a repeated sale id and a blank sale id are quarantined instead of being rolled up or counted twice.
        /// </summary>
        [Fact]
        public async Task MonthlyRollup_QuarantinesDuplicateAndBlankSaleIds()
        {
            (string root, string salesPath, string inventoryPath, string _, string _) = CreateMonthlyFixture();

            try
            {
                string sales = await File.ReadAllTextAsync(salesPath);
                sales += "S1,2026-03-01,SKU-001,USD,1,10.00\n";
                sales += ",2026-03-02,SKU-001,USD,1,10.00\n";
                await File.WriteAllTextAsync(salesPath, sales);

                RecipeRunner runner = new RecipeRunner(RecipeLibrary.Load(TestPaths.RecipesDirectory()));
                RecipeRun preview = await runner.PreviewAsync(
                    new RecipeRunRequest(
                        "monthly-sales-inventory-rollup",
                        inputPaths: new Dictionary<string, string>
                        {
                            ["sales"] = salesPath,
                            ["inventoryInput"] = inventoryPath
                        }),
                    CancellationToken.None);

                Assert.Equal(8L, preview.Result.Counts["totalSales"]);
                Assert.Equal(4L, preview.Result.Counts["validSales"]);
                Assert.Equal(4L, preview.Result.Counts["invalidSales"]);
                Assert.Equal(3L, preview.Result.Counts["rolledUpRows"]);
                Assert.Equal(8L, preview.Result.Counts["totalUnits"]);

                IReadOnlyList<IReadOnlyDictionary<string, object?>> quarantine = preview.Result.Outputs["quarantine"];
                Assert.Equal(4L, quarantine.Count);
                IReadOnlyDictionary<string, object?> duplicate = quarantine.Single(row => string.Equals(Text(row, "reason"), "duplicate-sale-id", StringComparison.Ordinal));
                IReadOnlyDictionary<string, object?> missing = quarantine.Single(row => string.Equals(Text(row, "reason"), "missing-sale-id", StringComparison.Ordinal));
                Assert.Equal("7", Text(duplicate, "rowNumber"));
                Assert.Equal("S1", Text(duplicate, "value"));
                Assert.Equal("8", Text(missing, "rowNumber"));
                Assert.Equal(string.Empty, Text(missing, "value"));
                Assert.Equal("2026-01", Text(preview.Result.Outputs["salesBySku"][0], "month"));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Proves that grants reject expired or exhausted budgets and input rows above their limit.
        /// </summary>
        [Fact]
        public async Task RecipeGrant_EnforcesExpiryRunsAndRowLimit()
        {
            RecipeRunner runner = new RecipeRunner(RecipeLibrary.Load(TestPaths.RecipesDirectory()));
            RecipeRun preview = await runner.PreviewAsync(new RecipeRunRequest("monthly-sales-inventory-rollup"), CancellationToken.None);
            DateTimeOffset future = DateTimeOffset.UtcNow.AddHours(1);
            Assert.Throws<ArgumentOutOfRangeException>(() => new RecipeGrant(preview.Result, "operator", future, 0, 100));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RecipeGrant(preview.Result, "operator", future, 1, 0));
            Assert.Throws<ArgumentException>(() => new RecipeGrant(preview.Result, "operator", DateTimeOffset.UtcNow.AddHours(-1), 1, 100));
            RecipeGrant tooSmall = new RecipeGrant(preview.Result, "operator", future, 1, 1);
            Assert.Throws<RecipeApprovalException>(() => tooSmall.EnsureAllows(preview.Result, 6));
            RecipeGrant enough = new RecipeGrant(preview.Result, "operator", future, 1, 100);
            enough.EnsureAllows(preview.Result, 6);

            RecipeGrant expiring = new RecipeGrant(preview.Result, "operator", DateTimeOffset.UtcNow.AddSeconds(1), 1, 100);
            await Task.Delay(1200);
            Assert.Throws<RecipeApprovalException>(() => expiring.EnsureAllows(preview.Result, 1));
        }

        /// <summary>
        /// Proves that bool parameters can be true and that decimal/int bounds are compared as numbers, not text.
        /// </summary>
        [Fact]
        public void RecipeSpec_ValidatesBoolAndNumericBounds()
        {
            RecipeParameter.ValidateValue("threshold", "bool", "true", null, null);
            RecipeParameter.ValidateValue("threshold", "bool", "false", null, "true");
            RecipeParameter.ValidateValue("threshold", "decimal", "7", "5", "10");
            RecipeParameter.ValidateValue("threshold", "int", "7", "2", "10");
            Assert.Throws<ArgumentException>(() => RecipeParameter.ValidateValue("threshold", "bool", "true", null, "false"));
        }

        /// <summary>
        /// Proves that JSON input mapping renames the source property to the target column.
        /// </summary>
        [Fact]
        public void Table_ParseJson_AppliesSourceToTargetMapping()
        {
            Dictionary<string, string> columns = new Dictionary<string, string>(StringComparer.Ordinal) { ["sku"] = "SKU" };
            Table table = Table.ParseJson("[{\"SKU\":\"1\"}]", columns);
            Assert.Equal(1, table.Count);
            Assert.Equal("1", table.Rows[0]["sku"]);
            Assert.DoesNotContain("SKU", table.Columns);
        }

        private static long CountDataLines(string path)
        {
            string[] lines = File.ReadAllLines(path);
            return lines.Length > 0 ? (long)lines.Length - 1 : 0L;
        }

        private static (string Root, string SalesPath, string InventoryPath, string OutputDirectory, string StatePath) CreateMonthlyFixture()
        {
            string root = TestPaths.CreateTempDirectory();
            string salesPath = Path.Combine(root, "sales.csv");
            string inventoryPath = Path.Combine(TestPaths.FixturesDirectory(), "inputs", "inventory.csv");
            string outputDirectory = Path.Combine(root, "output");
            string statePath = Path.Combine(root, "state.json");
            string sales = File.ReadAllText(Path.Combine(TestPaths.FixturesDirectory(), "inputs", "sales.csv"));
            File.WriteAllText(salesPath, sales);
            return (root, salesPath, inventoryPath, outputDirectory, statePath);
        }

        private static string Text(IReadOnlyDictionary<string, object?> row, string column)
        {
            object? value = row[column];
            if (value == null)
            {
                return string.Empty;
            }

            return value.ToString()!;
        }
    }
}
