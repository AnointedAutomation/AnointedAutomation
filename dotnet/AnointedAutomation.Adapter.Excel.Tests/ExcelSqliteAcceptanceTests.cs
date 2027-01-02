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
using ClosedXML.Excel;
using Microsoft.Data.Sqlite;
using Xunit;

namespace AnointedAutomation.Adapter.Excel.Tests
{
    /// <summary>Acceptance tests for the SQLite and Excel workbook source/target adapters (issue #1923).</summary>
    public sealed class ExcelSqliteAcceptanceTests
    {
        /// <summary>Proves an xlsx workbook migrates to a SQLite table and every row round-trips exactly.</summary>
        [Fact]
        public async Task ExcelToSqliteRoundTrip_VerifiesExactRows()
        {
            string xlsx = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Cell(1, 2).Value = "Name";
                sheet.Cell(1, 3).Value = "Score";
                sheet.Cell(2, 1).Value = "1";
                sheet.Cell(2, 2).Value = "Ada";
                sheet.Cell(2, 3).Value = 100L;
                sheet.Cell(3, 1).Value = "2";
                sheet.Cell(3, 2).Value = "Bob";
                sheet.Cell(3, 3).Value = 200L;
            });
            string db = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            try
            {
                CreateSqliteTable(db, "Contacts");
                ExcelSourceAdapter source = new ExcelSourceAdapter(xlsx, "Contacts");
                SQLiteTargetAdapter target = new SQLiteTargetAdapter("Data Source=" + db, "Contacts", "Id");
                MigrationPlan plan = BuildPlan("Contacts", "Contacts", "Id", "Id");
                string fingerprint = await source.GetFingerprintAsync(CancellationToken.None);
                MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());
                RunSummary summary = await engine.RunAsync(plan, source, target,
                    new MigrationRunOptions(dryRun: false, allowResume: false, fingerprint, plan.ComputePlanHash()), CancellationToken.None);

                Assert.Equal(2, summary.Total);
                Assert.Equal(2, summary.Written);
                Assert.Equal(0, summary.Failed);

                JsonObject ada = await AssertTargetRow(target, "1", "Ada", 100L);
                JsonObject bob = await AssertTargetRow(target, "2", "Bob", 200L);
                Assert.Equal("100", ada["Score"]!.ToJsonString());
                Assert.Equal("200", bob["Score"]!.ToJsonString());

                // Read the same rows back through the SQLite source to prove the database round-trips.
                await VerifyReadBackAsync(new SQLiteSourceAdapter("Data Source=" + db, "Contacts"), ("1", "Ada"), ("2", "Bob"));
            }
            finally
            {
                File.Delete(xlsx);
                File.Delete(db);
            }
        }

        /// <summary>Proves a file held open exclusively cannot be read through the adapter.</summary>
        [Fact]
        public async Task LockedFile_ReadIsRejected()
        {
            string xlsx = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Cell(2, 1).Value = 1L;
            });
            try
            {
                using FileStream lockStream = new FileStream(xlsx, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                ExcelSourceAdapter source = new ExcelSourceAdapter(xlsx, "Contacts");
                await Assert.ThrowsAnyAsync<IOException>(() => source.DiscoverSchemaAsync(CancellationToken.None));
            }
            finally
            {
                File.Delete(xlsx);
            }
        }

        /// <summary>Proves a preview/dry-run performs mapping and validation but zero target writes.</summary>
        [Fact]
        public async Task PreviewDryRun_WritesNothing()
        {
            string xlsx = TestHelpers.CreateWorkbook(workbook =>
            {
                IXLWorksheet sheet = workbook.AddWorksheet("Contacts");
                sheet.Cell(1, 1).Value = "Id";
                sheet.Cell(1, 2).Value = "Name";
                sheet.Cell(1, 3).Value = "Score";
                sheet.Cell(2, 1).Value = "1";
                sheet.Cell(2, 2).Value = "Ada";
                sheet.Cell(2, 3).Value = 100L;
            });
            string db = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            try
            {
                CreateSqliteTable(db, "Contacts");
                ExcelSourceAdapter source = new ExcelSourceAdapter(xlsx, "Contacts");
                SQLiteTargetAdapter target = new SQLiteTargetAdapter("Data Source=" + db, "Contacts", "Id");
                MigrationPlan plan = BuildPlan("Contacts", "Contacts", "Id", "Id");
                MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());
                RunSummary summary = await engine.RunAsync(plan, source, target,
                    new MigrationRunOptions(dryRun: true, allowResume: false, null, null), CancellationToken.None);

                Assert.True(summary.DryRun);
                Assert.Equal(1, summary.Total);
                Assert.Equal(0, summary.Written);
                Assert.Equal(1, summary.Skipped);
                // The dry run must not persist any row to the target.
                Assert.Null(await target.FindByKeyAsync("1", CancellationToken.None));
            }
            finally
            {
                File.Delete(xlsx);
                File.Delete(db);
            }
        }

        /// <summary>Proves a SQLite table migrates to an xlsx worksheet and every row round-trips exactly.</summary>
        [Fact]
        public async Task SqliteToExcelRoundTrip_VerifiesExactRows()
        {
            string db = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            string xlsx = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".xlsx");
            try
            {
                CreateSqliteTable(db, "Contacts");
                InsertSqliteRows(db, "Contacts");
                SQLiteSourceAdapter source = new SQLiteSourceAdapter("Data Source=" + db, "Contacts");
                ExcelTargetAdapter target = new ExcelTargetAdapter(xlsx, "Contacts", "Id", overwriteExisting: true);
                MigrationPlan plan = BuildPlan("Contacts", "Contacts", "Id", "Id");
                string fingerprint = await source.GetFingerprintAsync(CancellationToken.None);
                MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());
                RunSummary summary = await engine.RunAsync(plan, source, target,
                    new MigrationRunOptions(dryRun: false, allowResume: false, fingerprint, plan.ComputePlanHash()), CancellationToken.None);

                Assert.Equal(2, summary.Total);
                Assert.Equal(2, summary.Written);
                Assert.Equal(0, summary.Failed);

                // Read the written workbook back and verify exact rows.
                await VerifyReadBackAsync(new ExcelSourceAdapter(xlsx, "Contacts"), ("1", "Ada"), ("2", "Bob"));
            }
            finally
            {
                File.Delete(db);
                File.Delete(xlsx);
            }
        }

        private static async Task<JsonObject> AssertTargetRow(ITargetAdapter target, string key, string name, long score)
        {
            JsonObject? found = await target.FindByKeyAsync(key, CancellationToken.None);
            Assert.NotNull(found);
            if (found == null)
            {
                throw new InvalidOperationException("The target key '" + key + "' was not found.");
            }

            JsonObject row = found;
            Assert.Equal(key, row["Id"]!.GetValue<string>());
            Assert.Equal(name, row["Name"]!.GetValue<string>());
            Assert.Equal(score, row["Score"]!.GetValue<long>());
            return row;
        }

        private static MigrationPlan BuildPlan(string sourceSchemaName, string targetSchemaName, string sourceKeyField, string targetKeyField)
        {
            return new MigrationPlan(new MigrationPlanSpec
            {
                PlanVersion = "1.0",
                Name = "acceptance-plan",
                SourceSchemaName = sourceSchemaName,
                TargetSchemaName = targetSchemaName,
                SourceKeyField = sourceKeyField,
                TargetKeyField = targetKeyField,
                ApplyMode = ApplyMode.Upsert,
                DuplicatePolicy = DuplicatePolicy.Error,
                BatchSize = 10,
                Mappings = new FieldMapping[]
                {
                    FieldMapping.Create("Id", "Id").Required(),
                    FieldMapping.Create("Name", "Name").Required(),
                    FieldMapping.Create("Score", "Score").Required()
                },
                TargetSchema = new FieldSchema[]
                {
                    new FieldSchema("Id", FieldType.String, true, null),
                    new FieldSchema("Name", FieldType.String, true, null),
                    new FieldSchema("Score", FieldType.Integer, true, null)
                }
            });
        }

        private static void CreateSqliteTable(string dbPath, string tableName)
        {
            using SqliteConnection connection = new SqliteConnection("Data Source=" + dbPath);
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "CREATE TABLE IF NOT EXISTS " + tableName + "(Id TEXT PRIMARY KEY, Name TEXT, Score INTEGER)";
            command.ExecuteNonQuery();
        }

        private static void InsertSqliteRows(string dbPath, string tableName)
        {
            using SqliteConnection connection = new SqliteConnection("Data Source=" + dbPath);
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "INSERT INTO " + tableName + "(Id, Name, Score) VALUES (@id, @name, @score)";
            command.Parameters.Add(new SqliteParameter("@id", "1"));
            command.Parameters.Add(new SqliteParameter("@name", "Ada"));
            command.Parameters.Add(new SqliteParameter("@score", 100L));
            command.ExecuteNonQuery();
            command.Parameters.Clear();
            command.Parameters.Add(new SqliteParameter("@id", "2"));
            command.Parameters.Add(new SqliteParameter("@name", "Bob"));
            command.Parameters.Add(new SqliteParameter("@score", 200L));
            command.ExecuteNonQuery();
        }

        /// <summary>Reads every row back through <paramref name="back"/> and asserts each expected key maps to its name.</summary>
        private static async Task VerifyReadBackAsync(ISourceAdapter back, params (string Key, string Name)[] expected)
        {
            List<SourceRecord> readBack = await back.ReadAsync(CancellationToken.None).ToListAsync(CancellationToken.None);
            Assert.Equal(expected.Length, readBack.Count);
            foreach ((string key, string name) in expected)
            {
                SourceRecord record = readBack.Single(r => string.Equals(r.Data["Id"]!.ToString(), key, StringComparison.Ordinal));
                Assert.Equal(name, record.Data["Name"]!.ToString());
            }
        }
    }
}
