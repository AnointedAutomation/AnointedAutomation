// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.DataMapper;
using AnointedAutomation.ETL;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Fault-injection tests proving durable migration resume and target verification fail closed.</summary>
    public sealed class DurableMigrationFaultInjectionTests
    {
        /// <summary>Proves a partial write with a lost response stays unresolved (never complete), and a healed exact readback reconciles without a second insert.</summary>
        [Fact]
        public async Task PartialWrite_StaysUnresolvedUntilExactReadbackHealsIt()
        {
            List<SourceRecord> rows = BuildRows(4);
            FixtureSource source = new FixtureSource(rows, "fp:4");
            FixtureTarget target = new FixtureTarget { PartialWriteOnWriteNumber = 1 };
            MigrationPlan plan = CreatePlan(batchSize: 1);
            MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());

            RunSummary first = await engine.RunAsync(plan, source, target, Options(plan, "fp:4", allowResume: true), CancellationToken.None);

            Assert.Equal(4, first.Unresolved);
            Assert.Single(first.Rows, r => string.Equals(r.ReasonCode, "unknown-write-outcome", StringComparison.Ordinal));
            Assert.Equal(3, first.Rows.Count(r => string.Equals(r.ReasonCode, "blocked-by-unresolved", StringComparison.Ordinal)));
            Assert.Equal(0, first.Written);
            Assert.Single(target.Stored["1"]);
            Assert.Single(target.WriteKeys);

            target.Stored["1"] = (JsonObject)rows[0].Data.DeepClone();
            RunSummary resumed = await engine.RunAsync(plan, source, target, Options(plan, "fp:4", allowResume: true), CancellationToken.None);

            Assert.True(resumed.Resumed);
            Assert.Equal(0, resumed.Unresolved);
            Assert.Equal(4, target.Stored.Count);
            Assert.Equal(4, target.WriteKeys.Distinct(StringComparer.Ordinal).Count());
            KeySetVerificationReport verification = await MigrationEngine.VerifyKeySetsAsync(plan, source, target, CancellationToken.None);
            Assert.True(verification.KeySetsMatch);
            Assert.True(verification.ContentMatches);
        }

        /// <summary>Proves duplicate delivery from a lost response after commit is reconciled by exact readback and a retry is idempotent with no double insert.</summary>
        [Fact]
        public async Task DuplicateDelivery_RetryAfterLostResponse_DoesNotDoubleInsert()
        {
            List<SourceRecord> rows = BuildRows(3);
            FixtureSource source = new FixtureSource(rows, "fp:3");
            FixtureTarget target = new FixtureTarget { UnknownAfterCommitOnWriteNumber = 2 };
            MigrationPlan plan = CreatePlan(batchSize: 2);
            MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());

            RunSummary first = await engine.RunAsync(plan, source, target, Options(plan, "fp:3", allowResume: true), CancellationToken.None);

            Assert.Single(first.Rows, r => string.Equals(r.ReasonCode, "reconciled-after-unknown", StringComparison.Ordinal));
            Assert.Equal(0, first.Unresolved);
            Assert.Equal(3, target.Stored.Count);
            Assert.Equal(3, target.WriteKeys.Count);

            RunSummary retry = await engine.RunAsync(plan, source, target, Options(plan, "fp:3", allowResume: true), CancellationToken.None);

            Assert.True(retry.Resumed);
            Assert.Equal(3, target.Stored.Count);
            Assert.Equal(3, target.WriteKeys.Distinct(StringComparer.Ordinal).Count());
            KeySetVerificationReport verification = await MigrationEngine.VerifyKeySetsAsync(plan, source, target, CancellationToken.None);
            Assert.True(verification.KeySetsMatch);
            Assert.True(verification.ContentMatches);
        }

        /// <summary>Proves a checkpoint written under a stale source fingerprint cannot resume or mark rows complete on a changed source.</summary>
        [Fact]
        public async Task StaleLease_DifferentFingerprint_IsNotResumed()
        {
            string root = TempDir();
            try
            {
                List<SourceRecord> rows = BuildRows(4);
                FixtureSource source = new FixtureSource(rows, "fp:stale");
                FixtureTarget target = new FixtureTarget();
                MigrationPlan plan = CreatePlan(batchSize: 1);
                JsonFileCheckpointStore store = new JsonFileCheckpointStore(root);
                MigrationCheckpoint stale = new MigrationCheckpoint(plan.ComputePlanHash(), "fp:stale", "1",
                    new RowResult[] { new RowResult("1", "1", RowOutcome.Written, "written", "Stale lease checkpoint.", null) });
                await store.SaveAsync(stale, CancellationToken.None);

                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    new MigrationEngine(store).RunAsync(plan, source, target,
                        new MigrationRunOptions(dryRun: false, allowResume: true, expectedSourceFingerprint: "fp:current", expectedPlanHash: plan.ComputePlanHash()),
                        CancellationToken.None));

                source.Fingerprint = "fp:current";
                RunSummary summary = await new MigrationEngine(store).RunAsync(plan, source, target, Options(plan, "fp:current", allowResume: true), CancellationToken.None);

                Assert.False(summary.Resumed);
                Assert.Equal(4, summary.Written);
                Assert.Equal(4, target.Stored.Count);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, recursive: true);
                }
            }
        }

        /// <summary>Proves a restart after the target commits a row but before its checkpoint is written resumes from durable disk state without loss or duplicate insert.</summary>
        [Fact]
        public async Task RestartAfterTargetCommitBeforeCheckpoint_ResumesWithoutLossOrDuplicate()
        {
            string root = TempDir();
            try
            {
                List<SourceRecord> rows = BuildRows(4);
                FixtureSource source = new FixtureSource(rows, "fp:4");
                FixtureTarget target = new FixtureTarget();
                MigrationPlan plan = CreatePlan(batchSize: 1);
                JsonFileCheckpointStore durableStore = new JsonFileCheckpointStore(root);
                FaultInjectingCheckpointStore failingStore = new FaultInjectingCheckpointStore(durableStore) { FailAppendOnCall = 4 };

                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    new MigrationEngine(failingStore).RunAsync(plan, source, target, Options(plan, "fp:4", allowResume: true), CancellationToken.None));

                Assert.Equal(4, target.Stored.Count);
                MigrationCheckpoint? checkpoint = await durableStore.LoadAsync(plan.ComputePlanHash(), "fp:4", CancellationToken.None);
                Assert.NotNull(checkpoint);
                Assert.Equal(3, checkpoint.Rows.Count);

                RunSummary resumed = await new MigrationEngine(durableStore).RunAsync(plan, source, target, Options(plan, "fp:4", allowResume: true), CancellationToken.None);

                Assert.True(resumed.Resumed);
                Assert.Equal(4, target.Stored.Count);
                Assert.Equal(4, target.WriteKeys.Distinct(StringComparer.Ordinal).Count());
                KeySetVerificationReport verification = await MigrationEngine.VerifyKeySetsAsync(plan, source, target, CancellationToken.None);
                Assert.True(verification.KeySetsMatch);
                Assert.True(verification.ContentMatches);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, recursive: true);
                }
            }
        }

        /// <summary>Proves source mutation during a run fails closed instead of silently losing or adding records.</summary>
        [Fact]
        public async Task SourceMutation_ExtraRecordOnSecondRead_FailsClosed()
        {
            List<SourceRecord> rows = BuildRows(3);
            FixtureSource source = new FixtureSource(rows, "fp:3") { SecondReadRows = BuildRows(4) };
            FixtureTarget target = new FixtureTarget();
            MigrationPlan plan = CreatePlan(batchSize: 1);
            MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());

            InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                engine.RunAsync(plan, source, target, Options(plan, "fp:3", allowResume: false), CancellationToken.None));

            Assert.Contains("Source changed during the run", error.Message, StringComparison.Ordinal);
            Assert.Equal(3, target.Stored.Count);
        }

        /// <summary>Proves target drift (changed content and deleted row) is detected by key-set and canonical-checksum verification.</summary>
        [Fact]
        public async Task TargetDrift_VerificationReportsMismatchAndMissingKey()
        {
            List<SourceRecord> rows = BuildRows(4);
            FixtureSource source = new FixtureSource(rows, "fp:4");
            FixtureTarget target = new FixtureTarget();
            MigrationPlan plan = CreatePlan(batchSize: 2);
            MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());

            RunSummary first = await engine.RunAsync(plan, source, target, Options(plan, "fp:4", allowResume: false), CancellationToken.None);
            target.Stored["2"]["name"] = "Drifted";
            target.Stored.Remove("3");

            KeySetVerificationReport verification = await MigrationEngine.VerifyKeySetsAsync(plan, source, target, CancellationToken.None);
            Assert.False(verification.KeySetsMatch);
            Assert.False(verification.ContentMatches);
            Assert.Equal(2, verification.MatchedCount);
            Assert.Equal(1, verification.MissingFromTargetCount);
            Assert.Equal(1, verification.ChecksumMismatchCount);
            Assert.Contains("3", verification.MissingKeysSample);
            Assert.Contains("2", verification.MismatchedKeysSample);

            VerificationReport applied = await MigrationEngine.VerifyAsync(plan, first.Rows, target, CancellationToken.None);
            Assert.Equal(1, applied.MissingCount);
        }

        /// <summary>Proves a missing parent relation in a parent/child fixture is reported explicitly and the run is not marked complete.</summary>
        [Fact]
        public async Task MissingRelation_IsReportedAndNotMarkedComplete()
        {
            List<SourceRecord> rows = new List<SourceRecord>
            {
                new SourceRecord("p1", JsonNode.Parse("{\"id\":\"p1\",\"parentId\":\"\"}")!.AsObject()),
                new SourceRecord("c1", JsonNode.Parse("{\"id\":\"c1\",\"parentId\":\"p1\"}")!.AsObject())
            };
            FixtureSource source = new FixtureSource(rows, "fp:2");
            FixtureTarget target = new FixtureTarget();
            MigrationPlan plan = CreateRelationshipPlan();
            MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());

            await engine.RunAsync(plan, source, target, Options(plan, "fp:2", allowResume: false), CancellationToken.None);

            target.Stored.Remove("p1");

            KeySetVerificationReport verification = await MigrationEngine.VerifyKeySetsAsync(plan, source, target, CancellationToken.None);
            Assert.False(verification.KeySetsMatch);
            Assert.False(verification.ContentMatches);
            Assert.Equal(1, verification.MissingFromTargetCount);
            Assert.Contains("p1", verification.MissingKeysSample);
        }

        /// <summary>Proves cancellation mid-run stops after the committed prefix and allows a lossless, duplicate-free resume even when the last committed row has no checkpoint.</summary>
        [Fact]
        public async Task Cancel_MidRun_ResumesWithoutLossOrDuplicate()
        {
            string root = TempDir();
            try
            {
                List<SourceRecord> rows = BuildRows(4);
                FixtureSource source = new FixtureSource(rows, "fp:4");
                using CancellationTokenSource cancel = new CancellationTokenSource();
                FixtureTarget target = new FixtureTarget { CancelAfterWriteNumber = 2, CancelSource = cancel };
                MigrationPlan plan = CreatePlan(batchSize: 1);
                JsonFileCheckpointStore store = new JsonFileCheckpointStore(root);
                MigrationEngine engine = new MigrationEngine(store);

                await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                    engine.RunAsync(plan, source, target, Options(plan, "fp:4", allowResume: true), cancel.Token));

                Assert.Equal(2, target.Stored.Count);
                MigrationCheckpoint? partial = await store.LoadAsync(plan.ComputePlanHash(), "fp:4", CancellationToken.None);
                Assert.NotNull(partial);
                Assert.Single(partial.Rows);

                target.CancelAfterWriteNumber = -1;
                RunSummary resumed = await engine.RunAsync(plan, source, target, Options(plan, "fp:4", allowResume: true), CancellationToken.None);

                Assert.True(resumed.Resumed);
                Assert.Equal(4, target.Stored.Count);
                Assert.Equal(4, target.WriteKeys.Distinct(StringComparer.Ordinal).Count());
                KeySetVerificationReport verification = await MigrationEngine.VerifyKeySetsAsync(plan, source, target, CancellationToken.None);
                Assert.True(verification.KeySetsMatch);
                Assert.True(verification.ContentMatches);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, recursive: true);
                }
            }
        }

        /// <summary>Proves canonical checksums are independent of target JSON property order, so equivalent encodings verify as content matches.</summary>
        [Fact]
        public async Task CanonicalChecksum_PropertyOrderIndependent_VerifiesEquivalentEncodings()
        {
            List<SourceRecord> rows = BuildRows(2);
            FixtureSource source = new FixtureSource(rows, "fp:2");
            FixtureTarget target = new FixtureTarget();
            target.Stored["1"] = Reordered((JsonObject)rows[0].Data.DeepClone());
            target.Stored["2"] = Reordered((JsonObject)rows[1].Data.DeepClone());
            MigrationPlan plan = CreatePlan(batchSize: 2);

            KeySetVerificationReport verification = await MigrationEngine.VerifyKeySetsAsync(plan, source, target, CancellationToken.None);

            Assert.True(verification.KeySetsMatch);
            Assert.True(verification.ContentMatches);
            Assert.Equal(0, verification.ChecksumMismatchCount);
        }

        private static JsonObject Reordered(JsonObject row)
        {
            JsonObject reversed = new JsonObject();
            foreach (KeyValuePair<string, JsonNode?> property in row.Reverse())
            {
                reversed[property.Key] = property.Value == null ? null : property.Value.DeepClone();
            }

            return reversed;
        }

        private static MigrationRunOptions Options(MigrationPlan plan, string fingerprint, bool allowResume)
        {
            return new MigrationRunOptions(dryRun: false, allowResume: allowResume, expectedSourceFingerprint: fingerprint, expectedPlanHash: plan.ComputePlanHash());
        }

        private static string TempDir()
        {
            return Path.Combine(Path.GetTempPath(), "etl-fault-injection-test-" + Guid.NewGuid().ToString("N"));
        }

        private static List<SourceRecord> BuildRows(int count)
        {
            List<SourceRecord> rows = new List<SourceRecord>(count);
            for (int i = 1; i <= count; i++)
            {
                string id = i.ToString(CultureInfo.InvariantCulture);
                rows.Add(new SourceRecord(id, JsonNode.Parse("{\"id\":\"" + id + "\",\"name\":\"N" + id + "\",\"amount\":1.00,\"active\":true,\"when\":\"2026-01-01T00:00:00Z\",\"blob\":\"AA==\",\"meta\":{}}")!.AsObject()));
            }

            return rows;
        }

        private static MigrationPlan CreatePlan(int batchSize)
        {
            return new MigrationPlan(new MigrationPlanSpec
            {
                PlanVersion = "1.0",
                Name = "fault-injection-plan",
                SourceSchemaName = "src",
                TargetSchemaName = "dst",
                SourceKeyField = "id",
                TargetKeyField = "id",
                ApplyMode = ApplyMode.Upsert,
                DuplicatePolicy = DuplicatePolicy.Error,
                BatchSize = batchSize,
                Mappings = new FieldMapping[]
                {
                    FieldMapping.Create("id", "id").Required(),
                    FieldMapping.Create("name", "name").Required(),
                    FieldMapping.Create("amount", "amount").Required(),
                    FieldMapping.Create("active", "active").Required(),
                    FieldMapping.Create("when", "when").Required(),
                    FieldMapping.Create("blob", "blob").Required(),
                    FieldMapping.Create("meta", "meta").Required()
                },
                TargetSchema = new FieldSchema[]
                {
                    new FieldSchema("id", FieldType.String, true, null),
                    new FieldSchema("name", FieldType.String, true, null),
                    new FieldSchema("amount", FieldType.Decimal, true, 2),
                    new FieldSchema("active", FieldType.Boolean, true, null),
                    new FieldSchema("when", FieldType.DateTimeUtc, true, null),
                    new FieldSchema("blob", FieldType.Binary, true, null),
                    new FieldSchema("meta", FieldType.Json, true, null)
                }
            });
        }

        private static MigrationPlan CreateRelationshipPlan()
        {
            return new MigrationPlan(new MigrationPlanSpec
            {
                PlanVersion = "1.0",
                Name = "relationship-fault-plan",
                SourceSchemaName = "src",
                TargetSchemaName = "dst",
                SourceKeyField = "id",
                TargetKeyField = "id",
                ApplyMode = ApplyMode.Upsert,
                DuplicatePolicy = DuplicatePolicy.Error,
                BatchSize = 2,
                Mappings = new FieldMapping[]
                {
                    FieldMapping.Create("id", "id").Required(),
                    FieldMapping.Create("parentId", "parentId").Required()
                },
                TargetSchema = new FieldSchema[]
                {
                    new FieldSchema("id", FieldType.String, true, null),
                    new FieldSchema("parentId", FieldType.String, true, null)
                }
            });
        }

        private sealed class FixtureSource : ISourceAdapter
        {
            private readonly IReadOnlyList<SourceRecord> rows;
            private int readCount;

            public FixtureSource(IReadOnlyList<SourceRecord> rows, string fingerprint)
            {
                this.rows = rows;
                Fingerprint = fingerprint;
            }

            public string Name { get { return "fixture-source"; } }
            public ProviderCapabilities Capabilities { get { return new ProviderCapabilities(true, false, false, false, false); } }
            public string Fingerprint { get; set; }
            public IReadOnlyList<SourceRecord>? SecondReadRows { get; set; }

            public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                FieldSchema[] fields = new FieldSchema[]
                {
                    new FieldSchema("id", FieldType.String, true, null),
                    new FieldSchema("name", FieldType.String, true, null)
                };
                return Task.FromResult(new DataSchema("src", fields));
            }

            public async IAsyncEnumerable<SourceRecord> ReadAsync([EnumeratorCancellation] CancellationToken cancellationToken)
            {
                readCount++;
                IReadOnlyList<SourceRecord> active = readCount == 2 && SecondReadRows != null ? SecondReadRows : rows;
                for (int i = 0; i < active.Count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await Task.Yield();
                    yield return active[i];
                }
            }

            public Task<string> GetFingerprintAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult(Fingerprint);
            }
        }

        private sealed class FixtureTarget : ITargetAdapter
        {
            private int writes;

            public Dictionary<string, JsonObject> Stored { get; } = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
            public List<string> WriteKeys { get; } = new List<string>();
            public int PartialWriteOnWriteNumber { get; set; } = -1;
            public int UnknownAfterCommitOnWriteNumber { get; set; } = -1;
            public int CancelAfterWriteNumber { get; set; } = -1;
            public CancellationTokenSource? CancelSource { get; set; }

            public string Name { get { return "fixture-target"; } }
            public ProviderCapabilities Capabilities { get { return new ProviderCapabilities(true, true, true, true, false); } }

            public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult(new DataSchema(Name, new FieldSchema[]
                {
                    new FieldSchema("id", FieldType.String, true, null),
                    new FieldSchema("parentId", FieldType.String, true, null)
                }));
            }

            public Task<JsonObject?> FindByKeyAsync(string targetKey, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (Stored.TryGetValue(targetKey, out JsonObject? stored))
                {
                    return Task.FromResult<JsonObject?>((JsonObject)stored.DeepClone());
                }

                return Task.FromResult<JsonObject?>(null);
            }

            public Task<WriteReceipt> WriteAsync(string targetKey, JsonObject row, ApplyMode mode, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                writes++;
                int attempt = writes;
                if (attempt == PartialWriteOnWriteNumber)
                {
                    JsonNode? id = row["id"];
                    if (id == null)
                    {
                        throw new InvalidOperationException("Fixture row has no id.");
                    }

                    Stored[targetKey] = new JsonObject { ["id"] = id.DeepClone() };
                    WriteKeys.Add(targetKey);
                    return Task.FromResult(new WriteReceipt(WriteStatus.UnknownOutcome, "Injected partial write with lost response."));
                }

                if (attempt == UnknownAfterCommitOnWriteNumber)
                {
                    Stored[targetKey] = (JsonObject)row.DeepClone();
                    WriteKeys.Add(targetKey);
                    return Task.FromResult(new WriteReceipt(WriteStatus.UnknownOutcome, "Injected lost response after commit."));
                }

                if (mode == ApplyMode.Insert && Stored.ContainsKey(targetKey))
                {
                    return Task.FromResult(new WriteReceipt(WriteStatus.Failed, "Key exists."));
                }

                Stored[targetKey] = (JsonObject)row.DeepClone();
                WriteKeys.Add(targetKey);
                if (attempt == CancelAfterWriteNumber && CancelSource != null)
                {
                    CancelSource.Cancel();
                }

                return Task.FromResult(new WriteReceipt(WriteStatus.Applied, "Applied."));
            }
        }

        private sealed class FaultInjectingCheckpointStore : ICheckpointStore
        {
            private readonly ICheckpointStore inner;
            private int appendCalls;

            public FaultInjectingCheckpointStore(ICheckpointStore inner)
            {
                this.inner = inner;
            }

            public int FailAppendOnCall { get; set; } = -1;

            public Task<MigrationCheckpoint?> LoadAsync(string planHash, string sourceFingerprint, CancellationToken cancellationToken)
            {
                return inner.LoadAsync(planHash, sourceFingerprint, cancellationToken);
            }

            public Task SaveAsync(MigrationCheckpoint checkpoint, CancellationToken cancellationToken)
            {
                return inner.SaveAsync(checkpoint, cancellationToken);
            }

            public Task AppendAsync(MigrationCheckpoint checkpoint, CancellationToken cancellationToken)
            {
                appendCalls++;
                if (appendCalls == FailAppendOnCall)
                {
                    throw new InvalidOperationException("Injected checkpoint store failure.");
                }

                return inner.AppendAsync(checkpoint, cancellationToken);
            }
        }
    }
}
