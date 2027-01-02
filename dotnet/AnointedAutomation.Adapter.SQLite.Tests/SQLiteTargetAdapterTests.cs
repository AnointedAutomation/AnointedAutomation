// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Adapter.SQLite;
using AnointedAutomation.ETL;
using Microsoft.Data.Sqlite;
using Xunit;

namespace AnointedAutomation.Adapter.SQLite.Tests
{
    /// <summary>Tests for the SQLite target adapter.</summary>
    public sealed class SQLiteTargetAdapterTests
    {
        /// <summary>Proves the target supports read, write, upsert, readback and transactions.</summary>
        [Fact]
        public void Capabilities_ReadWriteUpsertReadback_Transactions()
        {
            string db = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            try
            {
                SQLiteTestHelpers.CreateSqliteTestTable(db, "Contacts");
                SQLiteTargetAdapter target = new SQLiteTargetAdapter("Data Source=" + db, "Contacts", "Id");
                Assert.True(target.Capabilities.CanRead);
                Assert.True(target.Capabilities.CanWrite);
                Assert.True(target.Capabilities.CanUpsert);
                Assert.True(target.Capabilities.CanReadBack);
                Assert.True(target.Capabilities.SupportsTransactions);
                Assert.Equal("SQLite", target.Name);
            }
            finally
            {
                File.Delete(db);
            }
        }

        /// <summary>Proves schema discovery reads columns from an existing table.</summary>
        [Fact]
        public async Task DiscoverSchema_ReadsColumns_FromExistingTable()
        {
            string db = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            try
            {
                SQLiteTestHelpers.CreateSqliteTestTable(db, "Contacts");
                SQLiteTargetAdapter target = new SQLiteTargetAdapter("Data Source=" + db, "Contacts", "Id");
                DataSchema schema = await target.DiscoverSchemaAsync(CancellationToken.None);

                Assert.Equal("Contacts", schema.Name);
                Assert.Equal(3, schema.Fields.Count);
                SQLiteTestHelpers.AssertSqliteField(schema, "Id", FieldType.String, false, null);
                SQLiteTestHelpers.AssertSqliteField(schema, "Name", FieldType.String, false, null);
                SQLiteTestHelpers.AssertSqliteField(schema, "Score", FieldType.Integer, false, null);
            }
            finally
            {
                File.Delete(db);
            }
        }

        /// <summary>Proves FindByKey returns null for a missing key.</summary>
        [Fact]
        public async Task FindByKey_MissingKey_ReturnsNull()
        {
            string db = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            try
            {
                SQLiteTestHelpers.CreateSqliteTestTable(db, "Contacts");
                SQLiteTargetAdapter target = new SQLiteTargetAdapter("Data Source=" + db, "Contacts", "Id");
                JsonObject? found = await target.FindByKeyAsync("missing", CancellationToken.None);
                Assert.Null(found);
            }
            finally
            {
                File.Delete(db);
            }
        }

        /// <summary>Proves insert fails when the key already exists.</summary>
        [Fact]
        public async Task InsertRow_DuplicateKey_Fails()
        {
            string db = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            try
            {
                SQLiteTestHelpers.CreateSqliteTestTable(db, "Contacts");
                SQLiteTestHelpers.InsertSqliteTestRows(db, "Contacts");
                SQLiteTargetAdapter target = new SQLiteTargetAdapter("Data Source=" + db, "Contacts", "Id");

                JsonObject row = new JsonObject
                {
                    ["Id"] = "1",
                    ["Name"] = "Ada",
                    ["Score"] = 100L
                };
                WriteReceipt receipt = await target.WriteAsync("1", row, ApplyMode.Insert, CancellationToken.None);
                Assert.Equal(WriteStatus.Failed, receipt.Status);
            }
            finally
            {
                File.Delete(db);
            }
        }

        /// <summary>Proves insert writes a row and readback returns it.</summary>
        [Fact]
        public async Task InsertRow_WritesRow_ReadBackByKey()
        {
            string db = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            try
            {
                SQLiteTestHelpers.CreateSqliteTestTable(db, "Contacts");
                SQLiteTargetAdapter target = new SQLiteTargetAdapter("Data Source=" + db, "Contacts", "Id");

                JsonObject row = new JsonObject
                {
                    ["Id"] = "1",
                    ["Name"] = "Ada",
                    ["Score"] = 100L
                };
                WriteReceipt receipt = await target.WriteAsync("1", row, ApplyMode.Insert, CancellationToken.None);
                Assert.Equal(WriteStatus.Applied, receipt.Status);

                await SQLiteTestHelpers.AssertSqliteTargetRow(target, "1", "Ada", 100L);
            }
            finally
            {
                File.Delete(db);
            }
        }

        /// <summary>Proves a missing target table throws.</summary>
        [Fact]
        public async Task MissingTable_Throws()
        {
            string db = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            try
            {
                SQLiteTargetAdapter target = new SQLiteTargetAdapter("Data Source=" + db, "MissingTable", "Id");
                await Assert.ThrowsAsync<InvalidOperationException>(() => target.DiscoverSchemaAsync(CancellationToken.None));
            }
            finally
            {
                File.Delete(db);
            }
        }

        /// <summary>Proves upsert updates an existing row by key.</summary>
        [Fact]
        public async Task UpsertRow_ExistingKey_UpdatesRow()
        {
            string db = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            try
            {
                SQLiteTestHelpers.CreateSqliteTestTable(db, "Contacts");
                SQLiteTestHelpers.InsertSqliteTestRows(db, "Contacts");
                SQLiteTargetAdapter target = new SQLiteTargetAdapter("Data Source=" + db, "Contacts", "Id");

                JsonObject row = new JsonObject
                {
                    ["Id"] = "1",
                    ["Name"] = "Ada Updated",
                    ["Score"] = 200L
                };
                WriteReceipt receipt = await target.WriteAsync("1", row, ApplyMode.Upsert, CancellationToken.None);
                Assert.Equal(WriteStatus.Applied, receipt.Status);

                await SQLiteTestHelpers.AssertSqliteTargetRow(target, "1", "Ada Updated", 200L);
            }
            finally
            {
                File.Delete(db);
            }
        }

        /// <summary>Proves upsert inserts a new row when the key does not exist.</summary>
        [Fact]
        public async Task UpsertRow_NewKey_InsertsRow()
        {
            string db = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            try
            {
                SQLiteTestHelpers.CreateSqliteTestTable(db, "Contacts");
                SQLiteTargetAdapter target = new SQLiteTargetAdapter("Data Source=" + db, "Contacts", "Id");

                JsonObject row = new JsonObject
                {
                    ["Id"] = "1",
                    ["Name"] = "Ada",
                    ["Score"] = 100L
                };
                WriteReceipt receipt = await target.WriteAsync("1", row, ApplyMode.Upsert, CancellationToken.None);
                Assert.Equal(WriteStatus.Applied, receipt.Status);

                await SQLiteTestHelpers.AssertSqliteTargetRow(target, "1", "Ada", 100L);
            }
            finally
            {
                File.Delete(db);
            }
        }
    }
}
