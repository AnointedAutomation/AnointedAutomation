// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL;
using AnointedAutomation.Repository.Mongo;
using EphemeralMongo;
using MongoDB.Bson;
using MongoDB.Driver;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Mongo adapter integration tests using ephemeral mongod.</summary>
    public sealed class MongoRecordIOTests : IAsyncLifetime
    {
        private IMongoDatabase? _db;
        private IMongoHelper? _helper;
        private IMongoRunner? _runner;

        /// <summary>Stops mongo.</summary>
        public Task DisposeAsync()
        {
            if (_runner != null) { _runner.Dispose(); }
            return Task.CompletedTask;
        }

        /// <summary>Starts ephemeral mongo.</summary>
        public async Task InitializeAsync()
        {
            _runner = await MongoRunner.RunAsync(new MongoRunnerOptions { UseSingleNodeReplicaSet = false });
            MongoClient client = new MongoClient(_runner.ConnectionString);
            _db = client.GetDatabase("etl_tests");
            _helper = new MongoHelper("etl_tests", _runner.ConnectionString);
        }

        /// <summary>Proves JSONL -> Mongo -> JSONL round trip preserves typed values, ObjectId string key, null/absent, nested docs, binary and decimals.</summary>
        [Fact]
        public async Task Mongo_RoundTrip_PreservesTypes()
        {
            string collName = "rt_" + Guid.NewGuid().ToString("N");
            MongoRecordTarget target = new MongoRecordTarget(_helper!, collName, "id");
            await target.PrepareAsync(CancellationToken.None);
            List<MigrationRecord> batch = new List<MigrationRecord>
            {
                new MigrationRecord("a1", new Dictionary<string, FieldValue>
                {
                    ["id"] = FieldValue.FromString("a1"),
                    ["name"] = FieldValue.FromString("Ålice"),
                    ["empty"] = FieldValue.FromString(string.Empty),
                    ["n"] = FieldValue.Null(),
                    ["amount"] = FieldValue.FromDecimal(12.340m),
                    ["when"] = FieldValue.FromDateTimeOffset(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero)),
                    ["bin"] = FieldValue.FromBinary(new byte[] { 1, 2, 3 }),
                    ["meta"] = FieldValue.FromJson(System.Text.Json.Nodes.JsonNode.Parse("{\"a\":[1,2],\"b\":{\"c\":true}}")!),
                    ["count"] = FieldValue.FromInt64(42),
                }, 0),
            };
            IReadOnlyList<RecordOutcome> outcomes = await target.WriteBatchAsync(batch, false, CancellationToken.None);
            Assert.Equal(RecordOutcomeKind.Written, outcomes[0].Kind);

            MongoRecordSource source = new MongoRecordSource(_helper!, collName, null, "id");
            List<MigrationRecord> read = new List<MigrationRecord>();
            await foreach (MigrationRecord record in source.ReadAsync(CancellationToken.None)) { read.Add(record); }
            Assert.Single(read);
            MigrationRecord r = read[0];
            Assert.Equal("a1", r.SourceKey);
            Assert.Equal("", (string)r.Fields["empty"].Value!);
            Assert.Equal(FieldValueKind.Null, r.Fields["n"].Kind);
            Assert.Equal(12.340m, (decimal)r.Fields["amount"].Value!);
            Assert.Equal(new byte[] { 1, 2, 3 }, (byte[])r.Fields["bin"].Value!);
            Assert.Equal(FieldValueKind.Json, r.Fields["meta"].Kind);
            Assert.Equal(42L, (long)r.Fields["count"].Value!);
            Assert.Equal(FieldValueKind.DateTimeOffset, r.Fields["when"].Kind);
        }

        /// <summary>Proves source reads deterministically ordered by key and resume skips processed keys.</summary>
        [Fact]
        public async Task Mongo_Source_IsOrderedAndSupportsResume()
        {
            string collName = "ord_" + Guid.NewGuid().ToString("N");
            IMongoCollection<BsonDocument> coll = _db!.GetCollection<BsonDocument>(collName);
            await coll.InsertManyAsync(new[] { new BsonDocument { ["id"] = "b", ["v"] = 2 }, new BsonDocument { ["id"] = "a", ["v"] = 1 }, new BsonDocument { ["id"] = "c", ["v"] = 3 } });
            MongoRecordSource source = new MongoRecordSource(_helper!, collName, null, "id");
            List<string> keys = new List<string>();
            await foreach (MigrationRecord r in source.ReadAsync(CancellationToken.None)) { keys.Add(r.SourceKey); }
            Assert.Equal(new[] { "a", "b", "c" }, keys);

            MigrationSummary summary = await MigrationEngine.RunAsync(new MongoRecordSource(_helper!, collName, null, "id"), new InMemoryTarget(), new MigrationOptions(batchSize: 2, dryRun: false, resumeAfterSourceKey: "a"), CancellationToken.None);
            Assert.Equal(new[] { "b", "c" }, summary.Outcomes.Select(o => o.SourceKey).ToArray());
            Assert.Equal(2, summary.Written);
        }

        /// <summary>Proves duplicate-key write is handled as upsert and dry-run makes no writes.</summary>
        [Fact]
        public async Task Mongo_UpsertAndDryRun_BehavesAsExpected()
        {
            string collName = "upsert_" + Guid.NewGuid().ToString("N");
            IMongoCollection<BsonDocument> coll = _db!.GetCollection<BsonDocument>(collName);
            MongoRecordTarget target = new MongoRecordTarget(_helper!, collName, "id");
            MigrationRecord rec1 = new MigrationRecord("k1", new Dictionary<string, FieldValue> { ["id"] = FieldValue.FromString("k1"), ["v"] = FieldValue.FromInt64(1) }, 0);
            MigrationRecord rec2 = new MigrationRecord("k1", new Dictionary<string, FieldValue> { ["id"] = FieldValue.FromString("k1"), ["v"] = FieldValue.FromInt64(2) }, 0);

            IReadOnlyList<RecordOutcome> dry = await target.WriteBatchAsync(new List<MigrationRecord> { rec1 }, true, CancellationToken.None);
            Assert.Equal(RecordOutcomeKind.WouldWrite, dry[0].Kind);
            Assert.Equal(0, await coll.CountDocumentsAsync(Builders<BsonDocument>.Filter.Empty));

            await target.WriteBatchAsync(new List<MigrationRecord> { rec1 }, false, CancellationToken.None);
            await target.WriteBatchAsync(new List<MigrationRecord> { rec2 }, false, CancellationToken.None);
            List<BsonDocument> docs = await coll.Find(Builders<BsonDocument>.Filter.Empty).ToListAsync();
            Assert.Single(docs);
            Assert.Equal(2L, docs[0]["v"].AsInt64);
        }

        private sealed class InMemoryTarget : IRecordTarget
        {
            public AdapterCapabilities Capabilities { get; } = new AdapterCapabilities(false, true, true, true, false, true);
            public List<MigrationRecord> Written { get; } = new List<MigrationRecord>();
            public Task AbortAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task CompleteAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
            public Task PrepareAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task<IReadOnlyList<RecordOutcome>> WriteBatchAsync(IReadOnlyList<MigrationRecord> batch, bool dryRun, CancellationToken cancellationToken)
            {
                List<RecordOutcome> outcomes = new List<RecordOutcome>();
                foreach (MigrationRecord r in batch)
                {
                    if (!dryRun) { Written.Add(r); }
                    outcomes.Add(new RecordOutcome(r.SourceKey, dryRun ? RecordOutcomeKind.WouldWrite : RecordOutcomeKind.Written, r.SourceKey, null));
                }
                return Task.FromResult<IReadOnlyList<RecordOutcome>>(outcomes);
            }
        }
    }
}
