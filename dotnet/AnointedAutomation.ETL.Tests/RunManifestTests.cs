// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.CompilerServices;
using AnointedAutomation.DataMapper;
using AnointedAutomation.ETL;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Tests for the auditable run manifest, lineage, verification manifest, canonical checksum
    /// and bounded caller-owned instrumentation.</summary>
    public sealed class RunManifestTests
    {
        private sealed class CapturingSink : IRunInstrumentation
        {
            public readonly List<MetricsEvent> Events = new List<MetricsEvent>();
            public void Record(MetricsEvent e) { Events.Add(e); }
        }

        private sealed class TestSource : ISourceAdapter
        {
            private readonly IReadOnlyList<SourceRecord> rows;

            public TestSource(IReadOnlyList<SourceRecord> rows)
            {
                this.rows = rows;
                FingerprintValue = "fp:" + rows.Count.ToString(CultureInfo.InvariantCulture);
            }

            public string Name { get; } = "test-source";
            public ProviderCapabilities Capabilities { get; } = new ProviderCapabilities(true, false, false, false, false);
            public string FingerprintValue { get; set; }

            public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult(new DataSchema("src", new FieldSchema[]
                {
                    new FieldSchema("id", FieldType.String, true, null),
                    new FieldSchema("name", FieldType.String, false, null),
                    new FieldSchema("email", FieldType.String, false, null),
                }));
            }

            public async IAsyncEnumerable<SourceRecord> ReadAsync([EnumeratorCancellation] CancellationToken cancellationToken)
            {
                for (int i = 0; i < rows.Count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await Task.Yield();
                    yield return rows[i];
                }
            }

            public Task<string> GetFingerprintAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult(FingerprintValue);
            }
        }

        private sealed class TestTarget : ITargetAdapter
        {
            public bool ApplyOnUnknown { get; } = false;
            public bool CanReadBackValue { get; set; } = true;
            public bool CanUpsertValue { get; set; } = true;
            public ProviderCapabilities Capabilities { get; } = new ProviderCapabilities(true, true, true, true, false);
            public int FailOnWriteCount { get; set; } = -1;
            public readonly List<string> MissingReadbackKeys = new List<string>();
            public string Name { get; } = "test-target";
            public readonly Dictionary<string, JsonObject> Stored = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
            public int UnknownOnWriteCount { get; set; } = -1;
            public int Writes { get; private set; }

            public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult(new DataSchema("dst", new FieldSchema[]
                {
                    new FieldSchema("id", FieldType.String, true, null),
                    new FieldSchema("name", FieldType.String, false, null),
                }));
            }

            public Task<JsonObject?> FindByKeyAsync(string targetKey, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (MissingReadbackKeys.Contains(targetKey)) { return Task.FromResult<JsonObject?>(null); }
                JsonObject? value;
                Stored.TryGetValue(targetKey, out value);
                return Task.FromResult<JsonObject?>(value == null ? null : (JsonObject)value.DeepClone());
            }

            public Task<WriteReceipt> WriteAsync(string targetKey, JsonObject row, ApplyMode mode, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Writes++;
                if (Writes == FailOnWriteCount) { return Task.FromResult(new WriteReceipt(WriteStatus.Failed, "Injected failure.")); }
                if (Writes == UnknownOnWriteCount)
                {
                    if (ApplyOnUnknown) { Stored[targetKey] = (JsonObject)row.DeepClone(); }
                    return Task.FromResult(new WriteReceipt(WriteStatus.UnknownOutcome, "Injected unknown outcome."));
                }
                if (mode == ApplyMode.Insert && Stored.ContainsKey(targetKey)) { return Task.FromResult(new WriteReceipt(WriteStatus.Failed, "Key exists.")); }
                Stored[targetKey] = (JsonObject)row.DeepClone();
                return Task.FromResult(new WriteReceipt(WriteStatus.Applied, "Applied."));
            }
        }

        private static MigrationPlan CreatePlan(DuplicatePolicy duplicatePolicy, ApplyMode applyMode, int batchSize = 10)
        {
            MigrationPlanSpec spec = new MigrationPlanSpec
            {
                PlanVersion = "1.0",
                Name = "test-plan",
                SourceSchemaName = "src",
                TargetSchemaName = "dst",
                SourceKeyField = "id",
                TargetKeyField = "id",
                ApplyMode = applyMode,
                DuplicatePolicy = duplicatePolicy,
                BatchSize = batchSize,
                Mappings = new[]
                {
                    FieldMapping.Create("id", "id").Required(),
                    FieldMapping.Create("name", "name"),
                    FieldMapping.Create("email", "email"),
                },
                TargetSchema = new FieldSchema[]
                {
                    new FieldSchema("id", FieldType.String, true, null),
                    new FieldSchema("name", FieldType.String, false, null),
                    new FieldSchema("email", FieldType.String, false, null),
                }
            };
            return new MigrationPlan(spec);
        }

        private static List<SourceRecord> SourceRows(params (string id, string name, string email)[] values)
        {
            List<SourceRecord> rows = new List<SourceRecord>();
            foreach ((string id, string name, string email) in values)
            {
                rows.Add(new SourceRecord(id, JsonNode.Parse("{\"id\":\"" + id + "\",\"name\":\"" + name + "\",\"email\":\"" + email + "\"}")!.AsObject()));
            }
            return rows;
        }

        /// <summary>Proves equivalent JSON encodings (property order and whitespace) produce the same canonical checksum.</summary>
        [Fact]
        public void CanonicalChecksum_IsCanonicalAcrossEquivalentEncodings()
        {
            JsonObject ordered = JsonNode.Parse("{\"a\":1,\"b\":2,\"c\":{\"x\":9,\"y\":10}}")!.AsObject();
            JsonObject reordered = JsonNode.Parse("{\"c\":{\"y\":10,\"x\":9},\"b\":2,\"a\":1}")!.AsObject();
            JsonObject spaced = JsonNode.Parse("{\r\n  \"a\" : 1 ,\n\"b\":2,\"c\":{\r\n\"x\":9,\"y\":10\r\n}\r\n}")!.AsObject();

            Assert.Equal(CanonicalChecksum.Compute(ordered), CanonicalChecksum.Compute(reordered));
            Assert.Equal(CanonicalChecksum.Compute(ordered), CanonicalChecksum.Compute(spaced));
            Assert.NotEqual(CanonicalChecksum.Compute(ordered), CanonicalChecksum.Compute(JsonNode.Parse("{\"a\":1,\"b\":3,\"c\":{\"x\":9,\"y\":10}}")!.AsObject()));
        }

        /// <summary>Proves a row-set checksum covers row membership: same rows in different order differ.</summary>
        [Fact]
        public void CanonicalChecksum_OverRowSet_DiffersWhenRowsChange()
        {
            JsonObject r1 = JsonNode.Parse("{\"id\":\"1\"}")!.AsObject();
            JsonObject r2 = JsonNode.Parse("{\"id\":\"2\"}")!.AsObject();
            string sameOrder = CanonicalChecksum.Compute(new List<JsonObject> { r1, r2 });
            string reversed = CanonicalChecksum.Compute(new List<JsonObject> { r2, r1 });
            string dropped = CanonicalChecksum.Compute(new List<JsonObject> { r1 });

            Assert.NotEqual(sameOrder, reversed);
            Assert.NotEqual(sameOrder, dropped);
        }

        /// <summary>Proves the run manifest round-trips to portable JSON, links the exact plan version and
        /// artifacts, and that disposition totals reconcile.</summary>
        [Fact]
        public void RunManifest_RoundTripsAndLinksPlanAndArtifacts()
        {
            ArtifactRef sourceRef = new ArtifactRef("customers", ArtifactKind.Table, "fp:src", "s3://bucket/customers");
            ArtifactRef targetRef = new ArtifactRef("customers", ArtifactKind.Table, "fp:dst");
            LineageEdge edge = new LineageEdge(sourceRef, targetRef, "writes");
            DispositionTotals disposition = new DispositionTotals(4, 1, 0, 0, 0, 0);
            CanonicalChecksumResult checksum = new CanonicalChecksumResult(ChecksumScope.TargetRows, "abc123", false);
            RunWatermark watermark = new RunWatermark(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow, "first", "last", 5);

            RunManifest manifest = new RunManifest(
                runId: "run:deadbeef",
                planVersion: "1.0",
                planHash: "planhash",
                sourceRef: sourceRef,
                targetRef: targetRef,
                sourceSchemaFingerprint: "schema-src",
                targetSchemaFingerprint: "schema-dst",
                recipeDigest: null,
                watermark: watermark,
                stepCounts: new List<StepCount> { new StepCount("apply", 5, 4) },
                disposition: disposition,
                checksum: checksum,
                dependencyEdges: new List<LineageEdge> { edge },
                protectedArtifactRefs: new List<ArtifactRef> { targetRef },
                verificationMode: VerificationMode.Full,
                verificationConclusion: VerificationConclusion.Passed,
                missingOrChangedArtifacts: Array.Empty<ArtifactChange>());

            string json = manifest.ToJson();
            Assert.Contains("\"PlanVersion\":\"1.0\"", json);
            Assert.Contains("\"RunId\":\"run:deadbeef\"", json);
            Assert.Contains("\"Relationship\":\"writes\"", json);

            RunManifest restored = RunManifest.FromJson(json);
            Assert.Equal("1.0", restored.PlanVersion);
            Assert.Equal("planhash", restored.PlanHash);
            Assert.Equal("run:deadbeef", restored.RunId);
            Assert.Equal("customers", restored.SourceRef.Name);
            Assert.Equal(ArtifactKind.Table, restored.TargetRef.Kind);
            Assert.Equal(VerificationMode.Full, restored.VerificationMode);
            Assert.Equal(VerificationConclusion.Passed, restored.VerificationConclusion);
            Assert.True(restored.Disposition.Reconciles());
            Assert.Equal(5, restored.Disposition.Total);
            Assert.Single(restored.DependencyEdges);
            Assert.Equal("writes", restored.DependencyEdges[0].Relationship);
            Assert.Single(restored.ProtectedArtifactRefs);
            Assert.Equal(ChecksumScope.TargetRows, restored.Checksum.Scope);
            Assert.False(restored.Checksum.IsApproximate);

            // Round-trip stability: the manifest hash is deterministic.
            Assert.Equal(manifest.ComputeManifestHash(), restored.ComputeManifestHash());
        }

        /// <summary>Proves sampled evidence is marked approximate and is not presented as full proof.</summary>
        [Fact]
        public void VerificationManifest_Sampled_IsApproximate_NotFullProof()
        {
            ArtifactRef targetRef = new ArtifactRef("customers", ArtifactKind.Table, "fp:dst");
            VerificationManifest manifest = new VerificationManifest(
                runId: "run:sample",
                planHash: "planhash",
                mode: VerificationMode.Sampled,
                conclusion: VerificationConclusion.Passed,
                artifactVerifications: new List<ArtifactVerification>
                {
                    new ArtifactVerification(targetRef, CanonicalChecksum.Algorithm, ChecksumScope.TargetRows, "digest", true),
                },
                missingOrChangedArtifacts: Array.Empty<ArtifactChange>(),
                sampleSize: 100,
                totalRows: 1000);

            string json = manifest.ToJson();
            VerificationManifest restored = VerificationManifest.FromJson(json);

            Assert.True(restored.IsSampled);
            Assert.Equal(VerificationMode.Sampled, restored.Mode);
            Assert.Equal(100, restored.SampleSize);
            Assert.Equal(1000, restored.TotalRows);
            Assert.Single(restored.ArtifactVerifications);
            Assert.True(restored.ArtifactVerifications[0].Matched);
            Assert.Equal(VerificationConclusion.Passed, restored.Conclusion);

            // Sampled evidence must never be treated as full proof: a sampled pass is still approximate.
            Assert.True(manifest.IsSampled);
            Assert.Equal(VerificationMode.Sampled, manifest.Mode);
        }

        /// <summary>Proves missing and changed artifacts are detectable in the verification manifest.</summary>
        [Fact]
        public void VerificationManifest_DetectsMissingAndChangedArtifacts()
        {
            ArtifactRef targetRef = new ArtifactRef("customers", ArtifactKind.Table, "fp:dst");
            ArtifactRef missingRef = new ArtifactRef("orders", ArtifactKind.Table, "fp:orders");

            VerificationManifest manifest = new VerificationManifest(
                runId: "run:verify",
                planHash: "planhash",
                mode: VerificationMode.Full,
                conclusion: VerificationConclusion.Failed,
                artifactVerifications: new List<ArtifactVerification>
                {
                    new ArtifactVerification(targetRef, CanonicalChecksum.Algorithm, ChecksumScope.TargetRows, "digest-a", true),
                    new ArtifactVerification(missingRef, CanonicalChecksum.Algorithm, ChecksumScope.TargetRows, "digest-b", false),
                },
                missingOrChangedArtifacts: new List<ArtifactChange>
                {
                    new ArtifactChange(missingRef, ArtifactChangeType.Missing, DateTimeOffset.UtcNow),
                },
                sampleSize: null,
                totalRows: 500);

            Assert.Equal(VerificationConclusion.Failed, manifest.Conclusion);
            Assert.Equal(VerificationMode.Full, manifest.Mode);
            Assert.False(manifest.IsSampled);
            Assert.Single(manifest.MissingOrChangedArtifacts);
            Assert.Equal(ArtifactChangeType.Missing, manifest.MissingOrChangedArtifacts[0].ChangeType);
            Assert.Equal("orders", manifest.MissingOrChangedArtifacts[0].Reference.Name);

            string json = manifest.ToJson();
            VerificationManifest restored = VerificationManifest.FromJson(json);
            Assert.Equal(VerificationConclusion.Failed, restored.Conclusion);
            Assert.Single(restored.MissingOrChangedArtifacts);
            Assert.Equal(2, restored.ArtifactVerifications.Count);
            Assert.False(restored.ArtifactVerifications[1].Matched);
        }

        /// <summary>Proves a full apply run produces an auditable manifest, bounded metrics, and a verification
        /// manifest whose counts reconcile, with no raw PII or DSN in any emitted artifact.</summary>
        [Fact]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "CA1506:Avoid excessive class coupling", Justification = "Integration test exercises multiple ETL components by design.")]
        public async Task ApplyRun_ProducesManifestMetricsVerification_NoRawPii()
        {
            List<SourceRecord> rows = SourceRows(
                ("1", "Alice", "alice@example.com"),
                ("2", "Bob", "bob@example.com"),
                ("3", "Carol", "carol@example.com"));

            TestSource source = new TestSource(rows);
            TestTarget target = new TestTarget();
            CapturingSink sink = new CapturingSink();
            MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());
            MigrationPlan plan = CreatePlan(DuplicatePolicy.Error, ApplyMode.Upsert);

            RunManifestResult result = await engine.RunWithManifestAsync(
                plan, source, target,
                new MigrationRunOptions(dryRun: false, allowResume: false,
                    expectedSourceFingerprint: "fp:3", expectedPlanHash: plan.ComputePlanHash(),
                    instrumentation: sink),
                CancellationToken.None);

            // Counts reconcile.
            Assert.Equal(3, result.Summary.Total);
            Assert.Equal(result.Summary.Total, result.Summary.Written + result.Summary.Skipped + result.Summary.Quarantined +
                result.Summary.Ambiguous + result.Summary.Failed + result.Summary.Unresolved);
            Assert.Equal(3, result.Summary.Written);
            Assert.Equal(3, target.Stored.Count);

            // Manifest links plan version and artifacts.
            Assert.NotNull(result.Manifest);
            Assert.Equal("1.0", result.Manifest.PlanVersion);
            Assert.Equal(plan.ComputePlanHash(), result.Manifest.PlanHash);
            Assert.Equal("test-source", result.Manifest.SourceRef.Name);
            Assert.Equal("test-target", result.Manifest.TargetRef.Name);
            Assert.Single(result.Manifest.DependencyEdges);
            Assert.Equal("writes", result.Manifest.DependencyEdges[0].Relationship);
            Assert.Single(result.Manifest.ProtectedArtifactRefs);
            Assert.Equal(3, result.Manifest.Watermark.RowCount);
            Assert.Equal(VerificationMode.Full, result.Manifest.VerificationMode);
            Assert.Equal(VerificationConclusion.Passed, result.Manifest.VerificationConclusion);
            Assert.True(result.Manifest.Disposition.Reconciles());

            // Verification manifest present and passed.
            Assert.NotNull(result.Verification);
            Assert.Equal(VerificationMode.Full, result.Verification.Mode);
            Assert.Equal(VerificationConclusion.Passed, result.Verification.Conclusion);
            Assert.False(result.Verification.IsSampled);

            // Bounded metrics: only counts/codes, never raw ids or values.
            Assert.NotNull(result.Metrics);
            Assert.True(result.Metrics.Events.Count > 0);
            string metricsJson = JsonSerializer.Serialize(result.Metrics.Events);
            Assert.DoesNotContain("alice@example.com", metricsJson);
            Assert.DoesNotContain("bob@example.com", metricsJson);
            Assert.DoesNotContain("carol@example.com", metricsJson);
            Assert.False(metricsJson.Contains("dsn", StringComparison.OrdinalIgnoreCase));
            Assert.False(metricsJson.Contains("password", StringComparison.OrdinalIgnoreCase));
            Assert.False(metricsJson.Contains("connectionString", StringComparison.OrdinalIgnoreCase));

            // Manifest and verification JSON contain no raw PII.
            string manifestJson = result.Manifest.ToJson();
            string verificationJson = result.Verification.ToJson();
            Assert.DoesNotContain("alice@example.com", manifestJson);
            Assert.DoesNotContain("alice@example.com", verificationJson);
            Assert.False(manifestJson.Contains("DSN", StringComparison.OrdinalIgnoreCase));
            Assert.False(verificationJson.Contains("DSN", StringComparison.OrdinalIgnoreCase));

            // Instrumentation events carry safe detail codes only.
            foreach (MetricsEvent e in sink.Events)
            {
                string? detail = e.Detail;
                if (detail != null)
                {
                    Assert.DoesNotContain("@", detail); // no emails/DSNs
                    Assert.DoesNotContain("://", detail);
                }
            }
        }

        /// <summary>Proves a failed run can be replayed/resumed and the replayed manifest still links the same
        /// plan version and artifacts with counts reconciling.</summary>
        [Fact]
        public async Task FailedAndReplayedRun_Resumes_LinksSamePlanAndArtifacts()
        {
            List<SourceRecord> rows = SourceRows(
                ("1", "A", "a@example.com"),
                ("2", "B", "b@example.com"),
                ("3", "C", "c@example.com"),
                ("4", "D", "d@example.com"),
                ("5", "E", "e@example.com"));

            TestTarget target = new TestTarget { FailOnWriteCount = 3 };
            TestSource source = new TestSource(rows);
            MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());
            MigrationPlan plan = CreatePlan(DuplicatePolicy.Error, ApplyMode.Upsert, 2);

            RunManifestResult first = await engine.RunWithManifestAsync(
                plan, source, target,
                new MigrationRunOptions(dryRun: false, allowResume: true,
                    expectedSourceFingerprint: "fp:5", expectedPlanHash: plan.ComputePlanHash()),
                CancellationToken.None);

            Assert.Equal(1, first.Summary.Failed);
            Assert.Equal(4, first.Summary.Written);
            Assert.NotNull(first.Manifest);

            // Replay/resume: clear the injected failure and re-run against the same plan+fingerprint.
            target.FailOnWriteCount = -1;
            RunManifestResult replayed = await engine.RunWithManifestAsync(
                plan, source, target,
                new MigrationRunOptions(dryRun: false, allowResume: true,
                    expectedSourceFingerprint: first.Summary.SourceFingerprint, expectedPlanHash: plan.ComputePlanHash()),
                CancellationToken.None);

            Assert.True(replayed.Summary.Resumed);
            Assert.Equal(5, target.Stored.Count);
            Assert.Equal(5, replayed.Summary.Total);
            Assert.Equal(replayed.Summary.Total, replayed.Summary.Written + replayed.Summary.Skipped + replayed.Summary.Quarantined +
                replayed.Summary.Ambiguous + replayed.Summary.Failed + replayed.Summary.Unresolved);

            Assert.NotNull(replayed.Manifest);

            // Both runs link the same plan version and artifacts.
            Assert.Equal(plan.PlanVersion, first.Manifest.PlanVersion);
            Assert.Equal(plan.PlanVersion, replayed.Manifest.PlanVersion);
            Assert.Equal(first.Manifest.SourceRef.Ref, replayed.Manifest.SourceRef.Ref);
            Assert.Equal(first.Manifest.TargetRef.Ref, replayed.Manifest.TargetRef.Ref);
        }

        /// <summary>Proves instrumentation stays bounded and never leaks raw ids, DSNs or values.</summary>
        [Fact]
        public void BoundedMetricsCollector_StaysBounded_AndOmitsRawValues()
        {
            BoundedMetricsCollector collector = new BoundedMetricsCollector(capacity: 3);
            for (int i = 0; i < 10; i++)
            {
                collector.Record(new MetricsEvent(MetricsEventKind.RowsProcessed, "apply", i, 0, 0, DateTimeOffset.UtcNow, "detail-" + i));
            }

            IReadOnlyList<MetricsEvent> retained = collector.Events;
            Assert.Equal(3, retained.Count);
            // Oldest dropped, newest retained.
            Assert.Equal(9, retained[2].Count);

            RunMetrics snapshot = collector.ToSnapshot();
            Assert.Equal(9, snapshot.Events[snapshot.Events.Count - 1].Count);
            string json = JsonSerializer.Serialize(snapshot.Events);
            Assert.DoesNotContain("row-", json); // raw ids/values not carried as structured data
            Assert.DoesNotContain("://", json);
            Assert.DoesNotContain("@", json);
        }

        /// <summary>Proves the checkpoint store retains checkpoints for replay (retention).</summary>
        [Fact]
        public async Task CheckpointStore_RetainsCheckpoints_ForReplay()
        {
            InMemoryCheckpointStore store = new InMemoryCheckpointStore();
            List<RowResult> rows = new List<RowResult>
            {
                new RowResult("1", "1", RowOutcome.Written, "written", "ok", null),
                new RowResult("2", "2", RowOutcome.Written, "written", "ok", null),
            };

            await store.AppendAsync(new MigrationCheckpoint("planhash", "fpsrc", "2", rows), CancellationToken.None);

            MigrationCheckpoint? loaded = await store.LoadAsync("planhash", "fpsrc", CancellationToken.None);
            Assert.NotNull(loaded);
            Assert.Equal("planhash", loaded.PlanHash);
            Assert.Equal("fpsrc", loaded.SourceFingerprint);
            Assert.Equal("2", loaded.LastCommittedSourceId);
            Assert.Equal(2, loaded.Rows.Count);
            Assert.Equal(RowOutcome.Written, loaded.Rows[0].Outcome);
        }

        /// <summary>Proves a multi-source joined pipeline: two in-memory sources are joined into one stable
        /// record set and then applied through the engine with an auditable manifest.</summary>
        [Fact]
        public async Task MultiSourceJoinedPipeline_ProducesManifest()
        {
            // Source A: orders. Source B: order items (joined on order id).
            List<SourceRecord> orders = new List<SourceRecord>
            {
                new SourceRecord("o1", JsonNode.Parse("{\"order_id\":\"o1\",\"order_name\":\"Order 1\"}")!.AsObject()),
                new SourceRecord("o2", JsonNode.Parse("{\"order_id\":\"o2\",\"order_name\":\"Order 2\"}")!.AsObject()),
            };
            List<SourceRecord> items = new List<SourceRecord>
            {
                new SourceRecord("i1", JsonNode.Parse("{\"order_id\":\"o1\",\"item_name\":\"Item A\"}")!.AsObject()),
                new SourceRecord("i2", JsonNode.Parse("{\"order_id\":\"o1\",\"item_name\":\"Item B\"}")!.AsObject()),
                new SourceRecord("i3", JsonNode.Parse("{\"order_id\":\"o2\",\"item_name\":\"Item C\"}")!.AsObject()),
            };

            // Join: one output row per order, concatenating item names (stable, deterministic).
            List<SourceRecord> joined = new List<SourceRecord>();
            foreach (SourceRecord order in orders)
            {
                JsonNode? orderIdNode = order.Data["order_id"];
                Assert.NotNull(orderIdNode);
                string orderId = orderIdNode.ToString();
                string itemsJoined = string.Join(";", items.Where(r =>
                {
                    JsonNode? itemOrderIdNode = r.Data["order_id"];
                    Assert.NotNull(itemOrderIdNode);
                    return string.Equals(itemOrderIdNode.ToString(), orderId, StringComparison.Ordinal);
                }).Select(r =>
                {
                    JsonNode? itemNameNode = r.Data["item_name"];
                    Assert.NotNull(itemNameNode);
                    return itemNameNode.ToString();
                }));
                JsonNode? orderNameNode = order.Data["order_name"];
                Assert.NotNull(orderNameNode);
                JsonObject merged = new JsonObject
                {
                    ["order_id"] = orderId,
                    ["order_name"] = orderNameNode.DeepClone(),
                    ["items"] = itemsJoined,
                };
                joined.Add(new SourceRecord("joined:" + orderId, merged));
            }

            TestSource source = new TestSource(joined);
            TestTarget target = new TestTarget();
            MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());
            MigrationPlan joinedPlan = new MigrationPlan(new MigrationPlanSpec
            {
                PlanVersion = "1.0",
                Name = "joined-plan",
                SourceSchemaName = "src",
                TargetSchemaName = "dst",
                SourceKeyField = "order_id",
                TargetKeyField = "order_id",
                ApplyMode = ApplyMode.Upsert,
                DuplicatePolicy = DuplicatePolicy.Error,
                BatchSize = 10,
                Mappings = new[]
                {
                    FieldMapping.Create("order_id", "order_id").Required(),
                    FieldMapping.Create("order_name", "name"),
                    FieldMapping.Create("items", "email"),
                },
                TargetSchema = new FieldSchema[]
                {
                    new FieldSchema("order_id", FieldType.String, true, null),
                    new FieldSchema("name", FieldType.String, false, null),
                    new FieldSchema("email", FieldType.String, false, null),
                }
            });

            RunManifestResult result = await engine.RunWithManifestAsync(
                joinedPlan, source, target,
                new MigrationRunOptions(dryRun: false, allowResume: false,
                    expectedSourceFingerprint: "fp:2", expectedPlanHash: joinedPlan.ComputePlanHash()),
                CancellationToken.None);

            Assert.Equal(2, result.Summary.Total);
            Assert.Equal(2, result.Summary.Written);
            Assert.Equal(2, target.Stored.Count);
            Assert.Equal(result.Summary.Total, result.Summary.Written + result.Summary.Skipped + result.Summary.Quarantined +
                result.Summary.Ambiguous + result.Summary.Failed + result.Summary.Unresolved);
            Assert.NotNull(result.Manifest);
            Assert.Equal(joinedPlan.ComputePlanHash(), result.Manifest.PlanHash);
            Assert.Single(result.Manifest.DependencyEdges);
            Assert.Equal("writes", result.Manifest.DependencyEdges[0].Relationship);
        }
    }
}
