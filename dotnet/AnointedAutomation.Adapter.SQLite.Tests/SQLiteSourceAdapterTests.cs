// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Adapter.SQLite;
using AnointedAutomation.ETL;
using Microsoft.Data.Sqlite;
using Xunit;

namespace AnointedAutomation.Adapter.SQLite.Tests
{
    /// <summary>Tests for the read-only SQLite source adapter.</summary>
    public sealed class SQLiteSourceAdapterTests
    {
        /// <summary>Proves the source cannot write and its name is SQLite.</summary>
        [Fact]
        public void Capabilities_ReadOnly_NoWrites()
        {
            string db = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            try
            {
                SQLiteTestHelpers.CreateSqliteTestTable(db, "Contacts");
                SQLiteSourceAdapter source = new SQLiteSourceAdapter("Data Source=" + db, "Contacts");
                Assert.True(source.Capabilities.CanRead);
                Assert.False(source.Capabilities.CanWrite);
                Assert.False(source.Capabilities.CanUpsert);
                Assert.True(source.Capabilities.CanReadBack);
                Assert.False(source.Capabilities.SupportsTransactions);
                Assert.Equal("SQLite", source.Name);
            }
            finally
            {
                File.Delete(db);
            }
        }

        /// <summary>Proves schema discovery reads columns from PRAGMA table_info.</summary>
        [Fact]
        public async Task DiscoverSchema_ReadsColumns_FromPragmaTableInfo()
        {
            string db = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            try
            {
                SQLiteTestHelpers.CreateSqliteTestTable(db, "Contacts");
                SQLiteSourceAdapter source = new SQLiteSourceAdapter("Data Source=" + db, "Contacts");
                DataSchema schema = await source.DiscoverSchemaAsync(CancellationToken.None);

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

        /// <summary>Proves the fingerprint is stable across calls.</summary>
        [Fact]
        public async Task GetFingerprint_ReturnsStableValue()
        {
            string db = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            try
            {
                SQLiteTestHelpers.CreateSqliteTestTable(db, "Contacts");
                SQLiteSourceAdapter source = new SQLiteSourceAdapter("Data Source=" + db, "Contacts");
                string first = await source.GetFingerprintAsync(CancellationToken.None);
                string second = await source.GetFingerprintAsync(CancellationToken.None);
                Assert.Equal(first, second);
                Assert.False(string.IsNullOrWhiteSpace(first));
            }
            finally
            {
                File.Delete(db);
            }
        }

        /// <summary>Proves a missing table throws instead of returning an empty result.</summary>
        [Fact]
        public void MissingTable_Throws()
        {
            string db = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            try
            {
                SQLiteTestHelpers.CreateSqliteTestTable(db, "Contacts");
                Assert.Throws<InvalidOperationException>(() => new SQLiteSourceAdapter("Data Source=" + db, "MissingTable"));
            }
            finally
            {
                File.Delete(db);
            }
        }

        /// <summary>Proves rows are read in stable rowid order.</summary>
        [Fact]
        public async Task ReadAsync_ReadsRows_InRowidOrder()
        {
            string db = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".db");
            try
            {
                SQLiteTestHelpers.CreateSqliteTestTable(db, "Contacts");
                SQLiteTestHelpers.InsertSqliteTestRows(db, "Contacts");

                SQLiteSourceAdapter source = new SQLiteSourceAdapter("Data Source=" + db, "Contacts");
                List<SourceRecord> records = new();
                await foreach (SourceRecord record in source.ReadAsync(CancellationToken.None))
                {
                    records.Add(record);
                }

                Assert.Equal(2, records.Count);
                Assert.Equal(new[] { "1", "2" }, records.Select(r => r.Data["Id"]!.GetValue<string>()).ToArray());
                Assert.Equal(new[] { "Ada", "Bob" }, records.Select(r => r.Data["Name"]!.GetValue<string>()).ToArray());
            }
            finally
            {
                File.Delete(db);
            }
        }
    }
}
