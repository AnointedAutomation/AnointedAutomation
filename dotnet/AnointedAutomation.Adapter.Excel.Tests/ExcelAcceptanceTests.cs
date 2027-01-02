// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Adapter.Excel;
using AnointedAutomation.Adapter.SQLite;
using AnointedAutomation.DataMapper;
using AnointedAutomation.ETL;
using AnointedAutomation.Utility.TypeMapping;
using ClosedXML.Excel;
using Microsoft.Data.Sqlite;
using Xunit;

namespace AnointedAutomation.Adapter.Excel.Tests
{
    /// <summary>Acceptance tests for Excel source and target adapters working end to end with SQLite targets.</summary>
    public sealed class ExcelAcceptanceTests
    {
        /// <summary>Proves a dry-run preview performs zero target writes while still reading every source row.</summary>
        [Fact]
        public async Task DryRun_PreviewDoesNotWriteTarget()
        {
            string xlsxPath = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Cell(1, 2).Value = "Name";
                sheet.Cell(2, 1).Value = 1L;
                sheet.Cell(2, 2).Value = "Alice";
            });

            string targetPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            using (SqliteConnection connection = new SqliteConnection("Data Source=" + targetPath))
            {
                await connection.OpenAsync(CancellationToken.None);
                using SqliteCommand command = connection.CreateCommand();
                command.CommandText = "CREATE TABLE contacts (id INTEGER PRIMARY KEY, name TEXT)";
                await command.ExecuteNonQueryAsync(CancellationToken.None);
            }

            try
            {
                ExcelSourceAdapter source = new ExcelSourceAdapter(xlsxPath, "Contacts");
                SQLiteTargetAdapter target = new SQLiteTargetAdapter("Data Source=" + targetPath, "contacts", "id");

                DataSchema targetSchema = await target.DiscoverSchemaAsync(CancellationToken.None);

                MigrationPlan plan = new MigrationPlan(new MigrationPlanSpec
                {
                    PlanVersion = "1.0",
                    Name = "excel-dry-run",
                    SourceSchemaName = "Contacts",
                    TargetSchemaName = "contacts",
                    SourceKeyField = "Id",
                    TargetKeyField = "id",
                    ApplyMode = ApplyMode.Upsert,
                    DuplicatePolicy = DuplicatePolicy.Error,
                    BatchSize = 10,
                    Mappings = new FieldMapping[]
                    {
                        FieldMapping.Create("Id", "id").Required(),
                        FieldMapping.Create("Name", "name").Required()
                    },
                    TargetSchema = targetSchema.Fields.ToArray()
                });

                MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());

                RunSummary summary = await engine.RunAsync(plan, source, target, new MigrationRunOptions(dryRun: true, allowResume: false, expectedSourceFingerprint: null), CancellationToken.None);

                Assert.True(summary.DryRun);
                Assert.Equal(1, summary.Total);
                Assert.Equal(0, summary.Written);

                JsonObject? found = await target.FindByKeyAsync("1", CancellationToken.None);
                Assert.Null(found);
            }
            finally
            {
                DeleteFile(xlsxPath);
                DeleteFile(targetPath);
            }
        }

        /// <summary>Proves exact row verification: after an Excel write, readback returns the exact values that were written.</summary>
        [Fact]
        public async Task ExactRowVerification_ReadbackMatchesWrittenValues()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".xlsx");

            try
            {
                ExcelTargetAdapter target = new ExcelTargetAdapter(path, "Contacts", "Id");

                JsonObject row = new JsonObject { ["Id"] = "7", ["Name"] = "Verified" };
                WriteReceipt receipt = await target.WriteAsync("7", row, ApplyMode.Insert, CancellationToken.None);
                Assert.Equal(WriteStatus.Applied, receipt.Status);

                JsonObject? found = await target.FindByKeyAsync("7", CancellationToken.None);
                Assert.NotNull(found);
                Assert.Equal("Verified", found["Name"]!.ToString());
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves output collision safety: writing to an existing .xlsx file is rejected by default and
        /// succeeds only when overwriteExisting is explicitly allowed.</summary>
        [Fact]
        public async Task OutputCollision_ExistingFileIsNotOverwrittenByDefault()
        {
            string path = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Cell(1, 2).Value = "Name";
            });

            try
            {
                ExcelTargetAdapter defaultTarget = new ExcelTargetAdapter(path, "Contacts", "Id");
                JsonObject row = new JsonObject { ["Id"] = "1", ["Name"] = "Alice" };
                WriteReceipt defaultReceipt = await defaultTarget.WriteAsync("1", row, ApplyMode.Insert, CancellationToken.None);
                Assert.Equal(WriteStatus.Failed, defaultReceipt.Status);

                ExcelTargetAdapter overwriteTarget = new ExcelTargetAdapter(path, "Contacts", "Id", overwriteExisting: true);
                WriteReceipt overwriteReceipt = await overwriteTarget.WriteAsync("1", row, ApplyMode.Insert, CancellationToken.None);
                Assert.Equal(WriteStatus.Applied, overwriteReceipt.Status);

                JsonObject? found = await overwriteTarget.FindByKeyAsync("1", CancellationToken.None);
                Assert.NotNull(found);
                Assert.Equal("Alice", found["Name"]!.ToString());
            }
            finally
            {
                DeleteFile(path);
            }
        }

        /// <summary>Proves writing to a read-only Excel workbook fails as a failed receipt instead of an unhandled exception.</summary>
        [Fact]
        public async Task ReadOnlyWorkbook_TargetWriteReturnsFailed()
        {
            string path = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Cell(1, 2).Value = "Name";
            });

            File.SetAttributes(path, FileAttributes.ReadOnly);

            try
            {
                ExcelTargetAdapter target = new ExcelTargetAdapter(path, "Contacts", "Id");
                JsonObject row = new JsonObject { ["Id"] = 1, ["Name"] = "Alice" };
                WriteReceipt receipt = await target.WriteAsync("1", row, ApplyMode.Insert, CancellationToken.None);

                Assert.Equal(WriteStatus.Failed, receipt.Status);
            }
            finally
            {
                File.SetAttributes(path, FileAttributes.Normal);
                DeleteFile(path);
            }
        }

        /// <summary>Proves a full xlsx-to-SQLite round trip: every Excel row is written to SQLite and read back with exact values.</summary>
        [Fact]
        public async Task RoundTrip_ExcelSourceToSQLiteTarget_VerifiesExactRows()
        {
            string xlsxPath = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Cell(1, 2).Value = "Name";
                sheet.Cell(1, 3).Value = "Amount";
                sheet.Cell(2, 1).Value = 1L;
                sheet.Cell(2, 2).Value = "Test1";
                sheet.Cell(2, 3).Value = 12.50;
                sheet.Cell(3, 1).Value = 2L;
                sheet.Cell(3, 2).Value = "Test2";
                sheet.Cell(3, 3).Value = 7.25;
                sheet.Cell(4, 1).Value = 3L;
                sheet.Cell(4, 2).Value = "Test3";
                sheet.Cell(4, 3).Value = 9.00;
                sheet.Cell(5, 1).Value = 4L;
                sheet.Cell(5, 2).Value = "Test4";
                sheet.Cell(5, 3).Value = 3.50;
            });

            string targetPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            using (SqliteConnection connection = new SqliteConnection("Data Source=" + targetPath))
            {
                await connection.OpenAsync(CancellationToken.None);
                using SqliteCommand command = connection.CreateCommand();
                command.CommandText = "CREATE TABLE contacts (id INTEGER PRIMARY KEY, name TEXT, amount REAL)";
                await command.ExecuteNonQueryAsync(CancellationToken.None);
            }

            try
            {
                ExcelSourceAdapter source = new ExcelSourceAdapter(xlsxPath, "Contacts");
                SQLiteTargetAdapter target = new SQLiteTargetAdapter("Data Source=" + targetPath, "contacts", "id");

                DataSchema targetSchema = await target.DiscoverSchemaAsync(CancellationToken.None);

                MigrationPlan plan = new MigrationPlan(new MigrationPlanSpec
                {
                    PlanVersion = "1.0",
                    Name = "excel-to-sqlite",
                    SourceSchemaName = "Contacts",
                    TargetSchemaName = "contacts",
                    SourceKeyField = "Id",
                    TargetKeyField = "id",
                    ApplyMode = ApplyMode.Upsert,
                    DuplicatePolicy = DuplicatePolicy.Error,
                    BatchSize = 10,
                    Mappings = new FieldMapping[]
                    {
                        FieldMapping.Create("Id", "id").Required(),
                        FieldMapping.Create("Name", "name").Required(),
                        FieldMapping.Create("Amount", "amount").Required()
                    },
                    TargetSchema = targetSchema.Fields.ToArray()
                });

                MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());
                string fingerprint = await source.GetFingerprintAsync(CancellationToken.None);

                RunSummary summary = await engine.RunAsync(plan, source, target, new MigrationRunOptions(dryRun: false, allowResume: false, expectedSourceFingerprint: fingerprint, expectedPlanHash: plan.ComputePlanHash()), CancellationToken.None);

                Assert.Equal(4, summary.Total);
                Assert.Equal(4, summary.Written);

                JsonObject? row1 = await target.FindByKeyAsync("1", CancellationToken.None);
                Assert.NotNull(row1);
                Assert.Equal("Test1", row1["name"]!.ToString());
                Assert.Equal(12.50m, (decimal)row1["amount"]!);

                JsonObject? row2 = await target.FindByKeyAsync("2", CancellationToken.None);
                Assert.NotNull(row2);
                Assert.Equal("Test2", row2["name"]!.ToString());
                Assert.Equal(7.25m, (decimal)row2["amount"]!);

                JsonObject? row3 = await target.FindByKeyAsync("3", CancellationToken.None);
                Assert.NotNull(row3);
                Assert.Equal("Test3", row3["name"]!.ToString());
                Assert.Equal(9.00m, (decimal)row3["amount"]!);

                JsonObject? row4 = await target.FindByKeyAsync("4", CancellationToken.None);
                Assert.NotNull(row4);
                Assert.Equal("Test4", row4["name"]!.ToString());
                Assert.Equal(3.50m, (decimal)row4["amount"]!);
            }
            finally
            {
                DeleteFile(xlsxPath);
                DeleteFile(targetPath);
            }
        }

        /// <summary>Proves a non-.xlsx extension is rejected with a clear unsupported-format error.</summary>
        [Fact]
        public void UnsupportedFormat_Csv_ThrowsNotSupported()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".csv");
            File.WriteAllText(path, "Id,Name\n1,Alice\n");

            try
            {
                Assert.Throws<NotSupportedException>(() => new ExcelSourceAdapter(path));
            }
            finally
            {
                DeleteFile(path);
            }
        }

        private static void DeleteFile(string path)
        {
            File.Delete(path);
        }
    }
}
