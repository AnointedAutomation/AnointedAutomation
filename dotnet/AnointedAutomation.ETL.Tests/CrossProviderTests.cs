// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Cross-provider file acceptance tests and conversion quarantine coverage.</summary>
    public sealed class CrossProviderTests
    {
        /// <summary>Proves unsupported target types, missing keys and unknown columns quarantine rows without false writes or silent field loss.</summary>
        [Fact]
        public async Task CsvConversionFailures_QuarantineAndCountEveryRow()
        {
            string dir = Path.Combine(Path.GetTempPath(), "etl-quarantine-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string path = Path.Combine(dir, "out.csv");
                List<MigrationRecord> rows = new List<MigrationRecord>
                {
                    new MigrationRecord("ok", new Dictionary<string, FieldValue> { ["id"] = FieldValue.FromString("ok"), ["name"] = FieldValue.FromString("Alice") }, 1),
                    new MigrationRecord("double", new Dictionary<string, FieldValue> { ["id"] = FieldValue.FromString("double"), ["name"] = FieldValue.FromDouble(1.5d) }, 2),
                    new MigrationRecord("objectid", new Dictionary<string, FieldValue> { ["id"] = FieldValue.FromString("objectid"), ["name"] = FieldValue.FromObjectId("64b7f0f0f0f0f0f0f0f0f0f0") }, 3),
                    new MigrationRecord("json", new Dictionary<string, FieldValue> { ["id"] = FieldValue.FromString("json"), ["name"] = FieldValue.FromJson(JsonNode.Parse("{\"a\":1}")!) }, 4),
                    new MigrationRecord("binary", new Dictionary<string, FieldValue> { ["id"] = FieldValue.FromString("binary"), ["name"] = FieldValue.FromBinary(new byte[] { 1, 2 }) }, 5),
                    new MigrationRecord("missing", new Dictionary<string, FieldValue> { ["name"] = FieldValue.FromString("no key") }, 6),
                    new MigrationRecord("extra", new Dictionary<string, FieldValue> { ["id"] = FieldValue.FromString("extra"), ["name"] = FieldValue.FromString("x"), ["unexpected"] = FieldValue.FromString("y") }, 7),
                };
                CsvRecordTarget target = new CsvRecordTarget(path, new CsvOptions(), new List<string> { "id", "name" }, "id");
                MigrationSummary summary = await MigrationEngine.RunAsync(new ListRecordSource(rows), target, new MigrationOptions(batchSize: 3, dryRun: false), CancellationToken.None);
                Assert.Equal(7, summary.Total);
                Assert.Equal(1, summary.Written);
                Assert.Equal(6, summary.Quarantined);
                Assert.Equal(0, summary.Failed + summary.Unknown);
                Assert.Contains(summary.Outcomes, outcome => string.Equals(outcome.SourceKey, "extra", StringComparison.Ordinal) && outcome.Kind == RecordOutcomeKind.Quarantined);
                string[] lines = await File.ReadAllLinesAsync(path);
                Assert.Equal(2, lines.Length);
                Assert.Equal("id,name", lines[0]);
                Assert.Equal("ok,Alice", lines[1]);
            }
            finally
            {
                if (Directory.Exists(dir)) { Directory.Delete(dir, recursive: true); }
            }
        }

        /// <summary>Proves a 30k-row CSV -> JSONL -> CSV round trip preserves every key, unicode sample and decimal aggregate, with deterministic resume and no-write preview.</summary>
        [Fact]
        public async Task CsvJsonl_30k_RoundTrip_VerifiesKeysAndAggregates()
        {
            string dir = Path.Combine(Path.GetTempPath(), "etl-cross-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string inputCsv = Path.Combine(dir, "input.csv");
                string jsonlPath = Path.Combine(dir, "data.jsonl");
                string previewCsv = Path.Combine(dir, "preview.csv");
                string outputCsv = Path.Combine(dir, "output.csv");
                CsvOptions options = new CsvOptions
                {
                    Delimiter = ',',
                    NullSentinel = "\\N",
                    EmptyStringIsNull = false,
                    DistinguishAbsentAsMissingColumn = true,
                    Encoding = new UTF8Encoding(false),
                    LineEnding = "\r\n",
                    IncludeHeader = true,
                };
                IReadOnlyList<string> columns = new List<string> { "id", "name", "amount", "note" };
                await SeedCsvAsync(inputCsv, options, columns, BuildRows(30000));
                await MigrateCsvToJsonlAsync(inputCsv, jsonlPath, options);
                await PreviewResumeAsync(jsonlPath, previewCsv, options, columns);
                await MigrateJsonlToCsvAsync(jsonlPath, outputCsv, options, columns);
                await VerifyCsvOutputAsync(outputCsv, options);
            }
            finally
            {
                if (Directory.Exists(dir)) { Directory.Delete(dir, recursive: true); }
            }
        }

        /// <summary>Proves CSV and JSONL migrate into isolated disposable MongoDB and back with deterministic key set and decimal aggregate preserved.</summary>
        [Fact]
        public async Task CsvJsonl_Mongo_IsolatedFixture_RoundTrip_PreservesKeysAndAggregate()
        {
            using EphemeralMongo.IMongoRunner runner = await EphemeralMongo.MongoRunner.RunAsync(new EphemeralMongo.MongoRunnerOptions { UseSingleNodeReplicaSet = false });
            AnointedAutomation.Repository.Mongo.MongoHelper mongo = new AnointedAutomation.Repository.Mongo.MongoHelper("etl_tests", runner.ConnectionString);
            string dir = Path.Combine(Path.GetTempPath(), "etl-mongo-cross-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string inputCsv = Path.Combine(dir, "input.csv");
                string jsonlPath = Path.Combine(dir, "data.jsonl");
                string outputCsv = Path.Combine(dir, "output.csv");
                CsvOptions options = new CsvOptions();
                IReadOnlyList<string> columns = new List<string> { "id", "name", "amount", "note" };
                await SeedCsvAsync(inputCsv, options, columns, BuildRows(3000));

                using (StreamReader csvReader = new StreamReader(inputCsv, new UTF8Encoding(false)))
                {
                    MigrationSummary toMongo = await MigrationEngine.RunAsync(new CsvRecordSource(csvReader, options, "id"), new MongoRecordTarget(mongo, "people_csv", "id"), new MigrationOptions(batchSize: 200), CancellationToken.None);
                    Assert.Equal(3000, toMongo.Written);
                }

                MigrationSummary mongoToJsonl = await MigrationEngine.RunAsync(new MongoRecordSource(mongo, "people_csv", null, "id", batchSize: 200), new JsonlRecordTarget(jsonlPath, "id"), new MigrationOptions(batchSize: 200), CancellationToken.None);
                Assert.Equal(3000, mongoToJsonl.Written);

                using (StreamReader jsonlReader = new StreamReader(jsonlPath, new UTF8Encoding(false)))
                {
                    MigrationSummary jsonlToMongo = await MigrationEngine.RunAsync(new JsonlRecordSource(jsonlReader, "id"), new MongoRecordTarget(mongo, "people_jsonl", "id"), new MigrationOptions(batchSize: 200), CancellationToken.None);
                    Assert.Equal(3000, jsonlToMongo.Written);
                }

                MigrationSummary mongoToCsv = await MigrationEngine.RunAsync(new StripFieldSource(new MongoRecordSource(mongo, "people_jsonl", null, "id", batchSize: 200), "_id"), new CsvRecordTarget(outputCsv, options, columns, "id"), new MigrationOptions(batchSize: 200), CancellationToken.None);
                Assert.Equal(0, mongoToCsv.Failed);
                Assert.Equal(0, mongoToCsv.Quarantined);
                Assert.Equal(0, mongoToCsv.Unknown);
                Assert.Equal(3000, mongoToCsv.Total);
                Assert.Equal(3000, mongoToCsv.Written);
                await VerifySmallCsvOutputAsync(outputCsv, options, 3000);
            }
            finally
            {
                if (Directory.Exists(dir)) { Directory.Delete(dir, recursive: true); }
            }
        }

        /// <summary>Proves duplicate keys across a Mongo target are applied as upserts and the final row count stays deterministic.</summary>
        [Fact]
        public async Task MongoTarget_DuplicateKeys_AcrossProviders_UpsertDeterministically()
        {
            using EphemeralMongo.IMongoRunner runner = await EphemeralMongo.MongoRunner.RunAsync(new EphemeralMongo.MongoRunnerOptions { UseSingleNodeReplicaSet = false });
            AnointedAutomation.Repository.Mongo.MongoHelper mongo = new AnointedAutomation.Repository.Mongo.MongoHelper("etl_tests", runner.ConnectionString);
            List<MigrationRecord> first = BuildRows(200);
            List<MigrationRecord> second = new List<MigrationRecord>();
            for (int i = 0; i < 200; i++)
            {
                string key = i.ToString("00000", CultureInfo.InvariantCulture);
                second.Add(new MigrationRecord(key, new Dictionary<string, FieldValue>
                {
                    ["id"] = FieldValue.FromString(key),
                    ["name"] = FieldValue.FromString("Updated " + key),
                    ["amount"] = FieldValue.FromDecimal((decimal)i / 100m),
                    ["note"] = FieldValue.FromString("updated"),
                }, i + 1));
            }
            MigrationSummary firstRun = await MigrationEngine.RunAsync(new ListRecordSource(first), new MongoRecordTarget(mongo, "dup_people", "id"), new MigrationOptions(batchSize: 50), CancellationToken.None);
            MigrationSummary secondRun = await MigrationEngine.RunAsync(new ListRecordSource(second), new MongoRecordTarget(mongo, "dup_people", "id"), new MigrationOptions(batchSize: 50), CancellationToken.None);
            Assert.Equal(200, firstRun.Written);
            Assert.Equal(200, secondRun.Written);

            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            string? sampleName = null;
            await foreach (MigrationRecord record in new MongoRecordSource(mongo, "dup_people", null, "id", batchSize: 50).ReadAsync(CancellationToken.None))
            {
                Assert.True(keys.Add(record.SourceKey));
                if (string.Equals(record.SourceKey, "00010", StringComparison.Ordinal)) { sampleName = (string)record.Fields["name"].Value!; }
            }
            Assert.Equal(200, keys.Count);
            Assert.Equal("Updated 00010", sampleName);
        }

        /// <summary>Proves Mongo to Mongo cross-provider fixture copies typed documents in an isolated disposable MongoDB with deterministic count and aggregate.</summary>
        [Fact]
        public async Task MongoToMongo_IsolatedFixture_RoundTrip_PreservesTypesAndAggregate()
        {
            using EphemeralMongo.IMongoRunner runner = await EphemeralMongo.MongoRunner.RunAsync(new EphemeralMongo.MongoRunnerOptions { UseSingleNodeReplicaSet = false });
            AnointedAutomation.Repository.Mongo.MongoHelper mongo = new AnointedAutomation.Repository.Mongo.MongoHelper("etl_tests", runner.ConnectionString);
            string sourceCollection = "src_" + Guid.NewGuid().ToString("N");
            string targetCollection = "dst_" + Guid.NewGuid().ToString("N");
            List<MigrationRecord> rows = BuildRows(3000);
            IReadOnlyList<RecordOutcome> seeded = await new MongoRecordTarget(mongo, sourceCollection, "id").WriteBatchAsync(rows, false, CancellationToken.None);
            Assert.All(seeded, outcome => Assert.Equal(RecordOutcomeKind.Written, outcome.Kind));

            MigrationSummary migrated = await MigrationEngine.RunAsync(new MongoRecordSource(mongo, sourceCollection, null, "id", batchSize: 128), new MongoRecordTarget(mongo, targetCollection, "id", batchSize: 128), new MigrationOptions(batchSize: 128), CancellationToken.None);
            Assert.Equal(3000, migrated.Written);
            Assert.Equal(0, migrated.Failed + migrated.Quarantined + migrated.Unknown);

            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            decimal sum = 0m;
            await foreach (MigrationRecord record in new MongoRecordSource(mongo, targetCollection, null, "id", batchSize: 128).ReadAsync(CancellationToken.None))
            {
                Assert.True(keys.Add(record.SourceKey));
                sum += (decimal)record.Fields["amount"].Value!;
            }
            Assert.Equal(3000, keys.Count);
            Assert.Equal(44985.00m, sum);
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
                    ["note"] = FieldValue.FromString("line1\nline2, \"quoted\""),
                }, i + 1));
            }
            return rows;
        }

        private static async Task MigrateCsvToJsonlAsync(string inputCsv, string jsonlPath, CsvOptions options)
        {
            using StreamReader csvReader = new StreamReader(inputCsv, new UTF8Encoding(false));
            JsonlRecordTarget jsonlTarget = new JsonlRecordTarget(jsonlPath, "id");
            MigrationSummary toJsonl = await MigrationEngine.RunAsync(new CsvRecordSource(csvReader, options, "id"), jsonlTarget, new MigrationOptions(batchSize: 512, dryRun: false), CancellationToken.None);
            Assert.Equal(30000, toJsonl.Total);
            Assert.Equal(30000, toJsonl.Written);
            Assert.True(File.Exists(jsonlPath));
        }

        private static async Task MigrateJsonlToCsvAsync(string jsonlPath, string outputCsv, CsvOptions options, IReadOnlyList<string> columns)
        {
            using StreamReader jsonlReader = new StreamReader(jsonlPath, new UTF8Encoding(false));
            CsvRecordTarget csvTarget = new CsvRecordTarget(outputCsv, options, columns, "id");
            MigrationSummary toCsv = await MigrationEngine.RunAsync(new JsonlRecordSource(jsonlReader, "id"), csvTarget, new MigrationOptions(batchSize: 512, dryRun: false), CancellationToken.None);
            Assert.Equal(30000, toCsv.Total);
            Assert.Equal(30000, toCsv.Written);
            Assert.Equal(0, toCsv.Failed + toCsv.Quarantined + toCsv.Unknown);
        }

        private static async Task PreviewResumeAsync(string jsonlPath, string previewCsv, CsvOptions options, IReadOnlyList<string> columns)
        {
            using StreamReader previewReader = new StreamReader(jsonlPath, new UTF8Encoding(false));
            CsvRecordTarget previewTarget = new CsvRecordTarget(previewCsv, options, columns, "id");
            MigrationSummary preview = await MigrationEngine.RunAsync(new JsonlRecordSource(previewReader, "id"), previewTarget, new MigrationOptions(batchSize: 512, dryRun: true, resumeAfterSourceKey: "00149"), CancellationToken.None);
            Assert.Equal(29850, preview.Total);
            Assert.Equal(29850, preview.WouldWrite);
            Assert.Equal(0, preview.Written);
            Assert.False(File.Exists(previewCsv));
            string? directory = Path.GetDirectoryName(previewCsv);
            if (directory != null) { Assert.Empty(Directory.GetFiles(directory, "preview.csv*")); }
        }

        private static async Task SeedCsvAsync(string inputCsv, CsvOptions options, IReadOnlyList<string> columns, List<MigrationRecord> rows)
        {
            CsvRecordTarget seed = new CsvRecordTarget(inputCsv, options, columns, "id");
            await seed.PrepareAsync(CancellationToken.None);
            IReadOnlyList<RecordOutcome> seeded = await seed.WriteBatchAsync(rows, false, CancellationToken.None);
            await seed.CompleteAsync(CancellationToken.None);
            Assert.Equal(rows.Count, seeded.Count);
            Assert.All(seeded, outcome => Assert.Equal(RecordOutcomeKind.Written, outcome.Kind));
        }

        private static async Task VerifyCsvOutputAsync(string outputCsv, CsvOptions options)
        {
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            decimal amountSum = 0m;
            string? firstKey = null;
            string? lastKey = null;
            string? sampleName = null;
            using StreamReader outputReader = new StreamReader(outputCsv, new UTF8Encoding(false));
            await foreach (MigrationRecord record in new CsvRecordSource(outputReader, options, "id").ReadAsync(CancellationToken.None))
            {
                Assert.True(keys.Add(record.SourceKey));
                if (firstKey == null) { firstKey = record.SourceKey; }
                lastKey = record.SourceKey;
                if (string.Equals(record.SourceKey, "12345", StringComparison.Ordinal))
                {
                    sampleName = (string)record.Fields["name"].Value!;
                }
                amountSum += decimal.Parse((string)record.Fields["amount"].Value!, CultureInfo.InvariantCulture);
            }
            Assert.Equal(30000, keys.Count);
            Assert.Equal("00000", firstKey);
            Assert.Equal("29999", lastKey);
            Assert.Equal("Ålice 12345", sampleName);
            Assert.Equal(4499850.00m, amountSum);
        }

        private static async Task VerifySmallCsvOutputAsync(string outputCsv, CsvOptions options, int expectedCount)
        {
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            decimal amountSum = 0m;
            using StreamReader outputReader = new StreamReader(outputCsv, new UTF8Encoding(false));
            await foreach (MigrationRecord record in new CsvRecordSource(outputReader, options, "id").ReadAsync(CancellationToken.None))
            {
                Assert.True(keys.Add(record.SourceKey));
                amountSum += decimal.Parse((string)record.Fields["amount"].Value!, CultureInfo.InvariantCulture);
            }
            Assert.Equal(expectedCount, keys.Count);
            decimal expectedSum = 0m;
            for (int i = 0; i < expectedCount; i++) { expectedSum += (decimal)i / 100m; }
            Assert.Equal(expectedSum, amountSum);
        }

        private sealed class ListRecordSource : IRecordSource
        {
            private readonly IReadOnlyList<MigrationRecord> _rows;

            public ListRecordSource(IReadOnlyList<MigrationRecord> rows)
            {
                _rows = rows;
            }

            public AdapterCapabilities Capabilities { get; } = new AdapterCapabilities(true, false, true, true, false, false);

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;

            public async IAsyncEnumerable<MigrationRecord> ReadAsync([EnumeratorCancellation] CancellationToken cancellationToken)
            {
                foreach (MigrationRecord row in _rows)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    yield return row;
                    await Task.Yield();
                }
            }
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
    }
}
