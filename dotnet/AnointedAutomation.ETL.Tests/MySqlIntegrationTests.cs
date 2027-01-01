// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using AnointedAutomation.ETL;
using AnointedAutomation.Logging;
using AnointedAutomation.Repository.Mongo;
using EphemeralMongo;
using MySqlConnector;
using Xunit;
using MySqlHelper = AnointedAutomation.Repository.MySql.MySqlHelper;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Isolated disposable MySQL integration fixtures; set ETL_MYSQL_CONNECTION_STRING to a disposable test server to run them.</summary>
    public sealed class MySqlIntegrationTests
    {
        private const string ConnectionStringEnv = "ETL_MYSQL_CONNECTION_STRING";

        /// <summary>Proves Mongo to MySQL fixture writes typed Mongo documents into an isolated disposable MySQL database and verifies count and decimal aggregate.</summary>
        [SkippableFact]
        public async Task MongoToMySql_CrossProvider_RoundTrip_Gated()
        {
            string? adminConnectionString = Environment.GetEnvironmentVariable(ConnectionStringEnv);
            Skip.If(string.IsNullOrWhiteSpace(adminConnectionString), "Set ETL_MYSQL_CONNECTION_STRING to a disposable MySQL server to run this integration test.");
            MySqlTestDatabase database = await MySqlTestDatabase.CreateAsync(adminConnectionString);
            try
            {
                await RunMongoToMySqlAsync(database);
            }
            finally
            {
                await database.DisposeAsync();
            }
        }

        /// <summary>Proves CSV/JSONL <-> MySQL round trips, duplicate-key upserts, deterministic resume, dry-run preview, key set and aggregate integrity in an isolated disposable database.</summary>
        [SkippableFact]
        public async Task MySql_CsvAndJsonl_RoundTrip_WithResumeAndUpsert_Gated()
        {
            string? adminConnectionString = Environment.GetEnvironmentVariable(ConnectionStringEnv);
            Skip.If(string.IsNullOrWhiteSpace(adminConnectionString), "Set ETL_MYSQL_CONNECTION_STRING to a disposable MySQL server to run this integration test.");
            string dir = Path.Combine(Path.GetTempPath(), "etl-mysql-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            MySqlTestDatabase? database = null;
            try
            {
                database = await MySqlTestDatabase.CreateAsync(adminConnectionString);
                await RunMySqlFileRoundTripAsync(database, dir);
            }
            finally
            {
                if (database != null) { await database.DisposeAsync(); }
                if (Directory.Exists(dir)) { Directory.Delete(dir, recursive: true); }
            }
        }

        private static List<MigrationRecord> BuildRows(int count)
        {
            List<MigrationRecord> rows = new List<MigrationRecord>(count);
            for (int i = 0; i < count; i++)
            {
                string key = i.ToString("00000", CultureInfo.InvariantCulture);
                rows.Add(new MigrationRecord(key, new Dictionary<string, FieldValue>
                {
                    ["id"] = FieldValue.FromString(key),
                    ["name"] = FieldValue.FromString("Ålice " + key),
                    ["amount"] = FieldValue.FromDecimal((decimal)i / 100m),
                }, i + 1));
            }
            return rows;
        }

        private static async Task CreatePeopleTableAsync(MySqlHelper helper)
        {
            await helper.ExecuteRawSqlAsync("CREATE TABLE `people` (`id` VARCHAR(64) NOT NULL PRIMARY KEY, `name` VARCHAR(255) NOT NULL, `amount` DECIMAL(18,2) NOT NULL) ENGINE=InnoDB").ConfigureAwait(false);
        }

        private static async Task ImportCsvFileAsync(string inputCsv, CsvOptions options, MySqlHelper helper, IReadOnlyList<string> columns)
        {
            using StreamReader csvReader = new StreamReader(inputCsv, new UTF8Encoding(false));
            MigrationSummary imported = await MigrationEngine.RunAsync(new CsvRecordSource(csvReader, options, "id"), new MySqlRecordTarget(helper, null, "people", columns, "id"), new MigrationOptions(batchSize: 50, dryRun: false), CancellationToken.None).ConfigureAwait(false);
            Assert.Equal(250, imported.Total);
            Assert.Equal(250, imported.Written);
        }

        private static async Task<(long Count, decimal Sum)> QueryAggregateAsync(string connectionString)
        {
            await using MySqlConnection connection = new MySqlConnection(connectionString);
            await connection.OpenAsync().ConfigureAwait(false);
            await using MySqlCommand command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*), COALESCE(SUM(`amount`), 0) FROM `people`;";
            await using DbDataReader reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
            Assert.True(await reader.ReadAsync().ConfigureAwait(false));
            return (reader.GetInt64(0), reader.GetDecimal(1));
        }

        private static async Task<string> QueryNameAsync(string connectionString, string id)
        {
            await using MySqlConnection connection = new MySqlConnection(connectionString);
            await connection.OpenAsync().ConfigureAwait(false);
            await using MySqlCommand command = connection.CreateCommand();
            command.CommandText = "SELECT `name` FROM `people` WHERE `id` = @id;";
            command.Parameters.AddWithValue("@id", id);
            object? value = await command.ExecuteScalarAsync().ConfigureAwait(false);
            if (value == null || value is DBNull) { throw new InvalidOperationException("Expected row not found."); }
            return Convert.ToString(value, CultureInfo.InvariantCulture) ?? throw new InvalidOperationException("Name could not be read.");
        }

        private static async Task RunMongoToMySqlAsync(MySqlTestDatabase database)
        {
            using IMongoRunner runner = await MongoRunner.RunAsync(new MongoRunnerOptions { UseSingleNodeReplicaSet = false }).ConfigureAwait(false);
            MySqlHelper mySqlHelper = new MySqlHelper(database.ConnectionString);
            await CreatePeopleTableAsync(mySqlHelper).ConfigureAwait(false);
            MongoHelper mongoHelper = new MongoHelper("etl_tests", runner.ConnectionString);
            string collectionName = "cross_" + Guid.NewGuid().ToString("N");
            List<MigrationRecord> rows = BuildRows(100);
            IReadOnlyList<RecordOutcome> mongoOutcomes = await new MongoRecordTarget(mongoHelper, collectionName, "id").WriteBatchAsync(rows, false, CancellationToken.None).ConfigureAwait(false);
            Assert.All(mongoOutcomes, outcome => Assert.Equal(RecordOutcomeKind.Written, outcome.Kind));
            IReadOnlyList<string> columns = new List<string> { "id", "name", "amount" };
            MigrationSummary migrated = await MigrationEngine.RunAsync(new StripFieldSource(new MongoRecordSource(mongoHelper, collectionName, null, "id"), "_id"), new MySqlRecordTarget(mySqlHelper, null, "people", columns, "id"), new MigrationOptions(batchSize: 25, dryRun: false), CancellationToken.None).ConfigureAwait(false);
            Assert.Equal(100, migrated.Written);
            Assert.Equal((100L, 49.50m), await QueryAggregateAsync(database.ConnectionString).ConfigureAwait(false));
        }

        private static async Task RunMySqlFileRoundTripAsync(MySqlTestDatabase database, string dir)
        {
            MySqlHelper helper = new MySqlHelper(database.ConnectionString);
            await CreatePeopleTableAsync(helper).ConfigureAwait(false);
            IReadOnlyList<string> columns = new List<string> { "id", "name", "amount" };
            CsvOptions options = new CsvOptions();
            List<MigrationRecord> rows = BuildRows(250);
            string inputCsv = Path.Combine(dir, "input.csv");
            string jsonlPath = Path.Combine(dir, "data.jsonl");
            string outputCsv = Path.Combine(dir, "output.csv");
            await SeedCsvAsync(inputCsv, options, columns, rows).ConfigureAwait(false);
            await ImportCsvFileAsync(inputCsv, options, helper, columns).ConfigureAwait(false);
            Assert.Equal((250L, 311.25m), await QueryAggregateAsync(database.ConnectionString).ConfigureAwait(false));
            await VerifyPreviewsAndResumeAsync(inputCsv, options, helper, columns, database.ConnectionString).ConfigureAwait(false);
            await VerifyMysqlToJsonlAndBackAsync(helper, options, columns, jsonlPath, outputCsv).ConfigureAwait(false);
            await VerifyDuplicateUpsertAsync(helper, columns, database.ConnectionString).ConfigureAwait(false);
            await VerifyCsvRowCountAsync(outputCsv, options).ConfigureAwait(false);
        }

        private static async Task SeedCsvAsync(string inputCsv, CsvOptions options, IReadOnlyList<string> columns, List<MigrationRecord> rows)
        {
            CsvRecordTarget seed = new CsvRecordTarget(inputCsv, options, columns, "id");
            await seed.PrepareAsync(CancellationToken.None).ConfigureAwait(false);
            await seed.WriteBatchAsync(rows, false, CancellationToken.None).ConfigureAwait(false);
            await seed.CompleteAsync(CancellationToken.None).ConfigureAwait(false);
        }

        private static async Task VerifyCsvRowCountAsync(string outputCsv, CsvOptions options)
        {
            long rowsInFinalCsv = 0;
            using StreamReader outputReader = new StreamReader(outputCsv, new UTF8Encoding(false));
            await foreach (MigrationRecord record in new CsvRecordSource(outputReader, options, "id").ReadAsync(CancellationToken.None))
            {
                rowsInFinalCsv++;
            }
            Assert.Equal(250, rowsInFinalCsv);
        }

        private static async Task VerifyDuplicateUpsertAsync(MySqlHelper helper, IReadOnlyList<string> columns, string connectionString)
        {
            List<MigrationRecord> duplicates = new List<MigrationRecord>
            {
                new MigrationRecord("00001", new Dictionary<string, FieldValue> { ["id"] = FieldValue.FromString("00001"), ["name"] = FieldValue.FromString("Updated A"), ["amount"] = FieldValue.FromDecimal(0.01m) }, 1),
                new MigrationRecord("00001", new Dictionary<string, FieldValue> { ["id"] = FieldValue.FromString("00001"), ["name"] = FieldValue.FromString("Updated B"), ["amount"] = FieldValue.FromDecimal(0.01m) }, 2),
            };
            IReadOnlyList<RecordOutcome> duplicateOutcomes = await new MySqlRecordTarget(helper, null, "people", columns, "id").WriteBatchAsync(duplicates, false, CancellationToken.None).ConfigureAwait(false);
            Assert.All(duplicateOutcomes, outcome => Assert.Equal(RecordOutcomeKind.Written, outcome.Kind));
            Assert.Equal((250L, 311.25m), await QueryAggregateAsync(connectionString).ConfigureAwait(false));
            Assert.Equal("Updated B", await QueryNameAsync(connectionString, "00001").ConfigureAwait(false));
        }

        private static async Task VerifyMysqlToJsonlAndBackAsync(MySqlHelper helper, CsvOptions options, IReadOnlyList<string> columns, string jsonlPath, string outputCsv)
        {
            MigrationSummary toJsonl = await MigrationEngine.RunAsync(new MySqlRecordSource(helper, null, "people", columns, "id", pageSize: 64), new JsonlRecordTarget(jsonlPath, "id"), new MigrationOptions(batchSize: 50, dryRun: false), CancellationToken.None).ConfigureAwait(false);
            Assert.Equal(250, toJsonl.Written);
            using (StreamReader jsonlReader = new StreamReader(jsonlPath, new UTF8Encoding(false)))
            {
                MigrationSummary fromJsonl = await MigrationEngine.RunAsync(new JsonlRecordSource(jsonlReader, "id"), new MySqlRecordTarget(helper, null, "people", columns, "id"), new MigrationOptions(batchSize: 50, dryRun: false), CancellationToken.None).ConfigureAwait(false);
                Assert.Equal(250, fromJsonl.Written);
            }
            MigrationSummary mysqlToCsv = await MigrationEngine.RunAsync(new MySqlRecordSource(helper, null, "people", columns, "id", pageSize: 64), new CsvRecordTarget(outputCsv, options, columns, "id"), new MigrationOptions(batchSize: 50, dryRun: false), CancellationToken.None).ConfigureAwait(false);
            Assert.Equal(250, mysqlToCsv.Written);
        }

        private static async Task VerifyPreviewsAndResumeAsync(string inputCsv, CsvOptions options, MySqlHelper helper, IReadOnlyList<string> columns, string connectionString)
        {
            using (StreamReader previewReader = new StreamReader(inputCsv, new UTF8Encoding(false)))
            {
                MigrationSummary preview = await MigrationEngine.RunAsync(new CsvRecordSource(previewReader, options, "id"), new MySqlRecordTarget(helper, null, "people", columns, "id"), new MigrationOptions(batchSize: 50, dryRun: true, resumeAfterSourceKey: "00049"), CancellationToken.None).ConfigureAwait(false);
                Assert.Equal(200, preview.Total);
                Assert.Equal(200, preview.WouldWrite);
                Assert.Equal(0, preview.Written);
            }
            Assert.Equal((250L, 311.25m), await QueryAggregateAsync(connectionString).ConfigureAwait(false));
            using (StreamReader resumeReader = new StreamReader(inputCsv, new UTF8Encoding(false)))
            {
                MigrationSummary resumed = await MigrationEngine.RunAsync(new CsvRecordSource(resumeReader, options, "id"), new MySqlRecordTarget(helper, null, "people", columns, "id"), new MigrationOptions(batchSize: 50, dryRun: false, resumeAfterSourceKey: "00049"), CancellationToken.None).ConfigureAwait(false);
                Assert.Equal(200, resumed.Total);
                Assert.Equal(200, resumed.Written);
            }
            Assert.Equal((250L, 311.25m), await QueryAggregateAsync(connectionString).ConfigureAwait(false));
        }

        private sealed class StripFieldSource : IRecordSource
        {
            private readonly string _field;
            private readonly IRecordSource _inner;

            public StripFieldSource(IRecordSource inner, string field)
            {
                _inner = inner;
                _field = field;
            }

            public AdapterCapabilities Capabilities => _inner.Capabilities;

            public ValueTask DisposeAsync() => _inner.DisposeAsync();

            public async IAsyncEnumerable<MigrationRecord> ReadAsync([EnumeratorCancellation] CancellationToken cancellationToken)
            {
                await foreach (MigrationRecord record in _inner.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    Dictionary<string, FieldValue> fields = new Dictionary<string, FieldValue>(StringComparer.Ordinal);
                    foreach (KeyValuePair<string, FieldValue> pair in record.Fields)
                    {
                        if (string.Equals(pair.Key, _field, StringComparison.Ordinal)) { continue; }
                        fields[pair.Key] = pair.Value;
                    }
                    yield return new MigrationRecord(record.SourceKey, fields, record.SourceLineNumber);
                }
            }
        }

        private sealed class MySqlTestDatabase : IAsyncDisposable
        {
            private readonly string _adminConnectionString;
            private readonly string _connectionString;
            private readonly string _databaseName;

            private MySqlTestDatabase(string adminConnectionString, string connectionString, string databaseName)
            {
                _adminConnectionString = adminConnectionString;
                _connectionString = connectionString;
                _databaseName = databaseName;
            }

            public string ConnectionString => _connectionString;

            public static async Task<MySqlTestDatabase> CreateAsync(string adminConnectionString)
            {
                string databaseName = "etl_test_" + Guid.NewGuid().ToString("N");
                MySqlConnectionStringBuilder adminBuilder = new MySqlConnectionStringBuilder(adminConnectionString) { Database = string.Empty };
                await using MySqlConnection admin = new MySqlConnection(adminBuilder.ConnectionString);
                await admin.OpenAsync().ConfigureAwait(false);
                await using (MySqlCommand command = admin.CreateCommand())
                {
                    command.CommandText = "CREATE DATABASE `" + databaseName + "` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;";
                    await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                }
                MySqlConnectionStringBuilder builder = new MySqlConnectionStringBuilder(adminConnectionString) { Database = databaseName };
                return new MySqlTestDatabase(adminBuilder.ConnectionString, builder.ConnectionString, databaseName);
            }

            public async ValueTask DisposeAsync()
            {
                try
                {
                    await using MySqlConnection admin = new MySqlConnection(_adminConnectionString);
                    await admin.OpenAsync().ConfigureAwait(false);
                    await using MySqlCommand command = admin.CreateCommand();
                    command.CommandText = "DROP DATABASE IF EXISTS `" + _databaseName + "`;";
                    await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    LogMessage.Warning("MySqlTestDatabase.DisposeAsync could not drop disposable database " + _databaseName + ".", ex);
                }
            }
        }
    }
}
