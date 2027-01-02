// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Adapter.SQLite;
using AnointedAutomation.DataMapper;
using AnointedAutomation.ETL;
using Microsoft.Data.Sqlite;
using Xunit;

namespace AnointedAutomation.Adapter.SQLite.Tests
{
    /// <summary>Acceptance tests for the SQLite source and target adapters (issue #1923).</summary>
    public sealed class SQLiteAcceptanceTests
    {
        /// <summary>Proves a missing database file fails instead of returning an empty result.</summary>
        [Fact]
        public void MissingDatabase_Throws()
        {
            string db = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            Assert.ThrowsAny<Exception>(() => new SQLiteSourceAdapter("Data Source=" + db, "Contacts"));
        }

        /// <summary>Proves a preview/dry-run performs mapping and validation but zero target writes.</summary>
        [Fact]
        public async Task PreviewDryRun_WritesNothing()
        {
            string sourceDb = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            string targetDb = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            try
            {
                SQLiteTestHelpers.CreateSqliteTestTable(sourceDb, "Contacts");
                SQLiteTestHelpers.InsertSqliteTestRows(sourceDb, "Contacts");
                SQLiteTestHelpers.CreateSqliteTestTable(targetDb, "Contacts");

                SQLiteSourceAdapter source = new SQLiteSourceAdapter("Data Source=" + sourceDb, "Contacts");
                SQLiteTargetAdapter target = new SQLiteTargetAdapter("Data Source=" + targetDb, "Contacts", "Id");
                MigrationPlan plan = SQLiteTestHelpers.BuildSqliteMigrationPlan("Contacts", "Contacts", "Id", "Id");
                MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());
                RunSummary summary = await engine.RunAsync(plan, source, target,
                    new MigrationRunOptions(dryRun: true, allowResume: false, null, null), CancellationToken.None);

                Assert.True(summary.DryRun);
                Assert.Equal(2, summary.Total);
                Assert.Equal(0, summary.Written);
                Assert.Equal(2, summary.Skipped);
                Assert.Null(await target.FindByKeyAsync("1", CancellationToken.None));
            }
            finally
            {
                File.Delete(sourceDb);
                File.Delete(targetDb);
            }
        }

        /// <summary>Proves a SQLite table migrates to another SQLite table and every row round-trips exactly.</summary>
        [Fact]
        public async Task SqliteToSqliteRoundTrip_VerifiesExactRows()
        {
            string sourceDb = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            string targetDb = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            try
            {
                SQLiteTestHelpers.CreateSqliteTestTable(sourceDb, "Contacts");
                SQLiteTestHelpers.InsertSqliteTestRows(sourceDb, "Contacts");

                SQLiteSourceAdapter source = new SQLiteSourceAdapter("Data Source=" + sourceDb, "Contacts");
                SQLiteTestHelpers.CreateSqliteTestTable(targetDb, "Contacts");
                SQLiteTargetAdapter target = new SQLiteTargetAdapter("Data Source=" + targetDb, "Contacts", "Id");

                MigrationPlan plan = SQLiteTestHelpers.BuildSqliteMigrationPlan("Contacts", "Contacts", "Id", "Id");
                string fingerprint = await source.GetFingerprintAsync(CancellationToken.None);
                MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());
                RunSummary summary = await engine.RunAsync(plan, source, target,
                    new MigrationRunOptions(dryRun: false, allowResume: false, fingerprint, plan.ComputePlanHash()), CancellationToken.None);

                Assert.Equal(2, summary.Total);
                Assert.Equal(2, summary.Written);
                Assert.Equal(0, summary.Failed);

                await SQLiteTestHelpers.AssertSqliteTargetRow(target, "1", "Ada", 100L);
                await SQLiteTestHelpers.AssertSqliteTargetRow(target, "2", "Bob", 200L);

                // Read back through the source adapter to prove exact round-trip.
                List<SourceRecord> readBack = new();
                await foreach (SourceRecord record in source.ReadAsync(CancellationToken.None))
                {
                    readBack.Add(record);
                }
                Assert.Equal(2, readBack.Count);
                Assert.Equal("1", readBack[0].Data["Id"]!.GetValue<string>());
                Assert.Equal("Ada", readBack[0].Data["Name"]!.GetValue<string>());
                Assert.Equal("2", readBack[1].Data["Id"]!.GetValue<string>());
                Assert.Equal("Bob", readBack[1].Data["Name"]!.GetValue<string>());
            }
            finally
            {
                File.Delete(sourceDb);
                File.Delete(targetDb);
            }
        }
    }
}
