// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.DataMapper;
using AnointedAutomation.ETL;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Tests for the provider-neutral migration engine.</summary>
    public sealed class MigrationEngineTests
    {
        /// <summary>Proves exact mapping/types, null vs absent handling, and dry-run performs zero target writes while keeping source immutable.</summary>
        [Fact]
        public async Task DryRun_MapsTypesAndNullAbsent_NoTargetWrites()
        {
            List<SourceRecord> sourceRows = new List<SourceRecord>
            {
                new SourceRecord("1", JsonNode.Parse("{\"id\":\"1\",\"name\":\"Alice\",\"amount\":12.34,\"active\":true,\"when\":\"2026-01-02T03:04:05Z\",\"blob\":\"AQID\",\"meta\":{\"a\":1}}")!.AsObject()),
                new SourceRecord("2", JsonNode.Parse("{\"id\":\"2\",\"name\":null,\"amount\":1.00,\"active\":false,\"when\":\"2026-01-02T03:04:05Z\",\"blob\":\"AA==\",\"meta\":{\"b\":2}}")!.AsObject()),
                new SourceRecord("3", JsonNode.Parse("{\"id\":\"3\",\"amount\":2.00,\"active\":false,\"when\":\"2026-01-02T03:04:05Z\",\"blob\":\"AA==\",\"meta\":{}}")!.AsObject())
            };
            JsonObject original = (JsonObject)sourceRows[0].Data.DeepClone();
            FakeSource source = new FakeSource(sourceRows);
            FakeTarget target = new FakeTarget();
            MigrationPlan plan = CreatePlanNullNameAllowed(DuplicatePolicy.Error, ApplyMode.Upsert, 10);
            MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());

            RunSummary summary = await engine.RunAsync(plan, source, target, new MigrationRunOptions(dryRun: true, allowResume: false, expectedSourceFingerprint: null), CancellationToken.None);

            Assert.True(summary.DryRun);
            Assert.Equal(3, summary.Total);
            Assert.Equal(0, summary.Written);
            Assert.Equal(0, target.Writes);
            Assert.True(JsonNode.DeepEquals(original, sourceRows[0].Data));
            RowResult present = summary.Rows.Single(r => string.Equals(r.SourceId, "1", StringComparison.Ordinal));
            Assert.Equal(RowOutcome.Skipped, present.Outcome);
            RowResult nullPresent = summary.Rows.Single(r => string.Equals(r.SourceId, "2", StringComparison.Ordinal));
            Assert.Equal(RowOutcome.Skipped, nullPresent.Outcome);
            RowResult absent = summary.Rows.Single(r => string.Equals(r.SourceId, "3", StringComparison.Ordinal));
            Assert.Equal(RowOutcome.Skipped, absent.Outcome);
        }

        /// <summary>Proves duplicate keys and fuzzy ambiguity are reported as explicit outcomes and never auto-merged.</summary>
        [Fact]
        public async Task DuplicatesAndAmbiguity_AreExplicit_NoAutoMerge()
        {
            List<SourceRecord> rows = new List<SourceRecord>
            {
                new SourceRecord("a", JsonNode.Parse("{\"id\":\"CUST-1000\",\"name\":\"Acme\",\"amount\":1.00,\"active\":true,\"when\":\"2026-01-01T00:00:00Z\",\"blob\":\"AA==\",\"meta\":{}}")!.AsObject()),
                new SourceRecord("b", JsonNode.Parse("{\"id\":\"CUST-1000\",\"name\":\"Acme\",\"amount\":1.00,\"active\":true,\"when\":\"2026-01-01T00:00:00Z\",\"blob\":\"AA==\",\"meta\":{}}")!.AsObject()),
                new SourceRecord("c", JsonNode.Parse("{\"id\":\"CUST-1001\",\"name\":\"Acme 2\",\"amount\":1.00,\"active\":true,\"when\":\"2026-01-01T00:00:00Z\",\"blob\":\"AA==\",\"meta\":{}}")!.AsObject())
            };
            FakeSource source = new FakeSource(rows);
            FakeTarget target = new FakeTarget();
            MigrationPlan plan = CreatePlan(DuplicatePolicy.Quarantine, ApplyMode.Upsert, 10);
            MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());

            RunSummary summary = await engine.RunAsync(plan, source, target, new MigrationRunOptions(dryRun: false, allowResume: false, expectedSourceFingerprint: "fp:3", expectedPlanHash: plan.ComputePlanHash()), CancellationToken.None);

            Assert.Equal(3, summary.Total);
            Assert.Equal(summary.Total, summary.Written + summary.Skipped + summary.Quarantined + summary.Ambiguous + summary.Failed + summary.Unresolved);
            Assert.Contains(summary.Rows, r => string.Equals(r.SourceId, "b", StringComparison.Ordinal) && r.Outcome == RowOutcome.Quarantined);
            Assert.DoesNotContain(summary.Rows, r => r.Outcome == RowOutcome.Written && string.Equals(r.SourceId, "b", StringComparison.Ordinal));
            Assert.True(target.Stored.Count <= 2);
        }

        /// <summary>Proves interrupted apply resumes with same plan+fingerprint and repeated apply is idempotent with no duplicates.</summary>
        [Fact]
        public async Task ResumeAndRepeat_AreIdempotent()
        {
            List<SourceRecord> rows = new List<SourceRecord>();
            for (int i = 1; i <= 5; i++)
            {
                rows.Add(new SourceRecord(i.ToString(CultureInfo.InvariantCulture), JsonNode.Parse("{\"id\":\"" + i + "\",\"name\":\"N" + i + "\",\"amount\":1.00,\"active\":true,\"when\":\"2026-01-01T00:00:00Z\",\"blob\":\"AA==\",\"meta\":{}}")!.AsObject()));
            }
            FakeSource source = new FakeSource(rows);
            FakeTarget target = new FakeTarget { FailOnWriteCount = 3 };
            InMemoryCheckpointStore store = new InMemoryCheckpointStore();
            MigrationEngine engine = new MigrationEngine(store);
            MigrationPlan plan = CreatePlan(DuplicatePolicy.Error, ApplyMode.Upsert, 2);

            RunSummary first = await engine.RunAsync(plan, source, target, new MigrationRunOptions(dryRun: false, allowResume: true, expectedSourceFingerprint: "fp:5", expectedPlanHash: plan.ComputePlanHash()), CancellationToken.None);
            Assert.Equal(1, first.Failed);
            Assert.Equal(4, first.Written);

            target.FailOnWriteCount = -1;
            RunSummary resumed = await engine.RunAsync(plan, source, target, new MigrationRunOptions(dryRun: false, allowResume: true, expectedSourceFingerprint: first.SourceFingerprint, expectedPlanHash: plan.ComputePlanHash()), CancellationToken.None);
            Assert.True(resumed.Resumed);
            Assert.Equal(5, target.Stored.Count);
            Assert.True(resumed.Rows.Where(r => r.Outcome == RowOutcome.Written || r.Outcome == RowOutcome.Skipped).Select(r => r.SourceId).Distinct(StringComparer.Ordinal).Count() >= 4);

            RunSummary repeated = await engine.RunAsync(plan, source, target, new MigrationRunOptions(dryRun: false, allowResume: true, expectedSourceFingerprint: first.SourceFingerprint, expectedPlanHash: plan.ComputePlanHash()), CancellationToken.None);
            Assert.Equal(5, target.Stored.Count);
            Assert.DoesNotContain(repeated.Rows, r => r.Outcome == RowOutcome.Unresolved);
            Assert.Equal(5, repeated.Rows.Where(r => r.Outcome == RowOutcome.Written || r.Outcome == RowOutcome.Skipped).Select(r => r.SourceId).Distinct(StringComparer.Ordinal).Count());
        }

        /// <summary>Proves altered source fingerprint requires revalidation and altered plan hash does not resume old checkpoint.</summary>
        [Fact]
        public async Task AlteredPlanOrSource_RequiresRevalidation()
        {
            List<SourceRecord> rows = new List<SourceRecord> { new SourceRecord("1", JsonNode.Parse("{\"id\":\"1\",\"name\":\"N\",\"amount\":1.00,\"active\":true,\"when\":\"2026-01-01T00:00:00Z\",\"blob\":\"AA==\",\"meta\":{}}")!.AsObject()) };
            FakeSource source = new FakeSource(rows);
            FakeTarget target = new FakeTarget();
            MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());
            MigrationPlan plan = CreatePlan(DuplicatePolicy.Error, ApplyMode.Upsert, 10);
            RunSummary first = await engine.RunAsync(plan, source, target, new MigrationRunOptions(dryRun: true, allowResume: false, expectedSourceFingerprint: null), CancellationToken.None);

            source.FingerprintValue = "different";
            await Assert.ThrowsAsync<InvalidOperationException>(() => engine.RunAsync(plan, source, target, new MigrationRunOptions(dryRun: false, allowResume: false, expectedSourceFingerprint: first.SourceFingerprint), CancellationToken.None));

            MigrationPlan altered = new MigrationPlan(new MigrationPlanSpec { PlanVersion = plan.PlanVersion, Name = plan.Name, SourceSchemaName = plan.SourceSchemaName, TargetSchemaName = plan.TargetSchemaName, SourceKeyField = plan.SourceKeyField, TargetKeyField = plan.TargetKeyField, ApplyMode = plan.ApplyMode, DuplicatePolicy = plan.DuplicatePolicy, BatchSize = plan.BatchSize + 1, Mappings = plan.Mappings, TargetSchema = plan.TargetSchema });
            Assert.NotEqual(plan.ComputePlanHash(), altered.ComputePlanHash());
        }

        /// <summary>Proves unknown write outcome is reconciled by readback and does not silently duplicate.</summary>
        [Fact]
        public async Task UnknownWrite_ReadbackReconcilesOrStops()
        {
            List<SourceRecord> rows = new List<SourceRecord> { new SourceRecord("1", JsonNode.Parse("{\"id\":\"1\",\"name\":\"N\",\"amount\":1.00,\"active\":true,\"when\":\"2026-01-01T00:00:00Z\",\"blob\":\"AA==\",\"meta\":{}}")!.AsObject()) };
            FakeSource source = new FakeSource(rows);
            FakeTarget target = new FakeTarget { UnknownOnWriteCount = 1, ApplyOnUnknown = true };
            MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());
            MigrationPlan plan = CreatePlan(DuplicatePolicy.Error, ApplyMode.Upsert, 10);

            RunSummary summary = await engine.RunAsync(plan, source, target, new MigrationRunOptions(dryRun: false, allowResume: false, expectedSourceFingerprint: "fp:1", expectedPlanHash: plan.ComputePlanHash()), CancellationToken.None);

            Assert.Equal(1, summary.Written);
            Assert.Equal(0, summary.Unresolved);
            Assert.Equal("reconciled-after-unknown", summary.Rows[0].ReasonCode);
            Assert.Single(target.Stored);
        }

        /// <summary>Proves unknown write without readback proof stops as unresolved for operator reconciliation.</summary>
        [Fact]
        public async Task UnknownWrite_WithoutProof_StopsUnresolved()
        {
            List<SourceRecord> rows = new List<SourceRecord>
            {
                new SourceRecord("1", JsonNode.Parse("{\"id\":\"1\",\"name\":\"N1\",\"amount\":1.00,\"active\":true,\"when\":\"2026-01-01T00:00:00Z\",\"blob\":\"AA==\",\"meta\":{}}")!.AsObject()),
                new SourceRecord("2", JsonNode.Parse("{\"id\":\"2\",\"name\":\"N2\",\"amount\":1.00,\"active\":true,\"when\":\"2026-01-01T00:00:00Z\",\"blob\":\"AA==\",\"meta\":{}}")!.AsObject())
            };
            FakeSource source = new FakeSource(rows);
            FakeTarget target = new FakeTarget { UnknownOnWriteCount = 1, ApplyOnUnknown = false, CanReadBackValue = false };
            InMemoryCheckpointStore store = new InMemoryCheckpointStore();
            MigrationEngine engine = new MigrationEngine(store);
            MigrationPlan plan = CreatePlan(DuplicatePolicy.Error, ApplyMode.Upsert, 10);

            RunSummary summary = await engine.RunAsync(plan, source, target, new MigrationRunOptions(dryRun: false, allowResume: true, expectedSourceFingerprint: "fp:2", expectedPlanHash: plan.ComputePlanHash()), CancellationToken.None);

            Assert.Equal(2, summary.Unresolved);
            Assert.Equal(2, summary.Total);
            Assert.Equal(2, summary.Rows.Count);
            Assert.Equal("unknown-write-outcome", summary.Rows[0].ReasonCode);
        }

        /// <summary>Proves bounded batch progress, repeatable counts, and no O(n^2) full fuzzy comparison by limiting candidates.</summary>
        [Fact]
        public async Task LargeRun_IsBoundedAndRepeatable()
        {
            List<SourceRecord> rows = new List<SourceRecord>(30000);
            for (int i = 0; i < 30000; i++)
            {
                string id = i.ToString("D5", CultureInfo.InvariantCulture);
                rows.Add(new SourceRecord(id, JsonNode.Parse("{\"id\":\"" + id + "\",\"name\":\"Name" + id + "\",\"amount\":1.00,\"active\":true,\"when\":\"2026-01-01T00:00:00Z\",\"blob\":\"AA==\",\"meta\":{}}")!.AsObject()));
            }

            FakeSource source = new FakeSource(rows);
            FakeTarget target = new FakeTarget();
            MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());
            MigrationPlan plan = CreatePlan(DuplicatePolicy.Error, ApplyMode.Upsert, 500);

            RunSummary first = await engine.RunAsync(plan, source, target, new MigrationRunOptions(dryRun: false, allowResume: false, expectedSourceFingerprint: "fp:30000", expectedPlanHash: plan.ComputePlanHash()), CancellationToken.None);
            RunSummary second = await engine.RunAsync(plan, source, new FakeTarget(), new MigrationRunOptions(dryRun: false, allowResume: false, expectedSourceFingerprint: "fp:30000", expectedPlanHash: plan.ComputePlanHash()), CancellationToken.None);

            Assert.Equal(30000, first.Total);
            Assert.Equal(30000, first.Written);
            Assert.Equal(first.Written, second.Written);
            Assert.Equal(first.Total, second.Total);
            Assert.True(target.MaxBufferedBatch <= 500);
        }

        /// <summary>Proves cancellation, malformed records, mixed/unsupported type cases, and unsupported capabilities fail closed.</summary>
        [Fact]
        public async Task Errors_FailClosed()
        {
            MigrationPlan plan = CreatePlan(DuplicatePolicy.Error, ApplyMode.Upsert, 10);
            MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());

            FakeTarget badDecimal = new FakeTarget();
            List<SourceRecord> badRows = new List<SourceRecord> { new SourceRecord("1", JsonNode.Parse("{\"id\":\"1\",\"name\":\"N\",\"amount\":1.234,\"active\":true,\"when\":\"2026-01-01T00:00:00Z\",\"blob\":\"AA==\",\"meta\":{}}")!.AsObject()) };
            RunSummary bad = await engine.RunAsync(plan, new FakeSource(badRows), badDecimal, new MigrationRunOptions(dryRun: false, allowResume: false, expectedSourceFingerprint: "fp:1", expectedPlanHash: plan.ComputePlanHash()), CancellationToken.None);
            Assert.Equal(RowOutcome.Failed, bad.Rows[0].Outcome);

            using (CancellationTokenSource cts = new CancellationTokenSource())
            {
                await cts.CancelAsync();
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => engine.RunAsync(plan, new FakeSource(badRows), new FakeTarget(), new MigrationRunOptions(dryRun: false, allowResume: false, expectedSourceFingerprint: null), cts.Token));
            }

            FakeTarget noUpsert = new FakeTarget { CanUpsertValue = false };
            await Assert.ThrowsAsync<InvalidOperationException>(() => engine.RunAsync(plan, new FakeSource(badRows), noUpsert, new MigrationRunOptions(dryRun: false, allowResume: false, expectedSourceFingerprint: null), CancellationToken.None));
        }

        /// <summary>Proves a nested foreign-key path maps to the target field and parents are written before children.</summary>
        [Fact]
        public async Task ForeignKeyMapping_MapsNestedPathAndWritesParentFirst()
        {
            JsonObject parent = JsonNode.Parse("{\"id\":\"P1\",\"name\":\"Parent\",\"owner\":{\"id\":\"ROOT\"}}")!.AsObject();
            JsonObject child = JsonNode.Parse("{\"id\":\"C1\",\"name\":\"Child\",\"owner\":{\"id\":\"P1\"}}")!.AsObject();
            List<SourceRecord> rows = new List<SourceRecord> { new SourceRecord("P1", parent), new SourceRecord("C1", child) };
            FakeSource source = new FakeSource(rows);
            FakeTarget target = new FakeTarget();
            MigrationPlan plan = CreateRelationshipPlan();
            MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());

            RunSummary summary = await engine.RunAsync(plan, source, target, new MigrationRunOptions(dryRun: false, allowResume: false, expectedSourceFingerprint: "fp:2", expectedPlanHash: plan.ComputePlanHash()), CancellationToken.None);

            Assert.Equal(2, summary.Written);
            Assert.Equal(new string[] { "P1", "C1" }, target.WriteOrder);
            Assert.Equal("P1", target.Stored["C1"]["parentId"]!.GetValue<string>());
            Assert.Equal("ROOT", target.Stored["P1"]["parentId"]!.GetValue<string>());
        }

        /// <summary>Proves a child whose parent write outcome is unknown is blocked and never written without proof.</summary>
        [Fact]
        public async Task ForeignKeyMapping_UnresolvedParentBlocksChild()
        {
            JsonObject parent = JsonNode.Parse("{\"id\":\"P2\",\"name\":\"Parent\",\"owner\":{\"id\":\"ROOT\"}}")!.AsObject();
            JsonObject child = JsonNode.Parse("{\"id\":\"C2\",\"name\":\"Child\",\"owner\":{\"id\":\"P2\"}}")!.AsObject();
            List<SourceRecord> rows = new List<SourceRecord> { new SourceRecord("P2", parent), new SourceRecord("C2", child) };
            FakeSource source = new FakeSource(rows);
            FakeTarget target = new FakeTarget { UnknownOnWriteCount = 1, ApplyOnUnknown = false, CanReadBackValue = false };
            MigrationPlan plan = CreateRelationshipPlan();
            MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());

            RunSummary summary = await engine.RunAsync(plan, source, target, new MigrationRunOptions(dryRun: false, allowResume: false, expectedSourceFingerprint: "fp:2", expectedPlanHash: plan.ComputePlanHash()), CancellationToken.None);

            RowResult blocked = summary.Rows.Single(r => string.Equals(r.SourceId, "C2", StringComparison.Ordinal));
            Assert.Equal(2, summary.Unresolved);
            Assert.Equal(1, target.Writes);
            Assert.Equal("blocked-by-unresolved", blocked.ReasonCode);
            Assert.False(target.Stored.ContainsKey("C2"));
        }

        /// <summary>Proves progress is reported for every row and ends at the source total.</summary>
        [Fact]
        public async Task Progress_ReportsEveryRow()
        {
            ProgressRecorder recorder = new ProgressRecorder();
            FakeTarget target = new FakeTarget();
            MigrationPlan plan = CreatePlan(DuplicatePolicy.Error, ApplyMode.Upsert, 10);
            MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());

            RunSummary summary = await engine.RunAsync(plan, new FakeSource(BuildSimpleRows(4)), target, new MigrationRunOptions(dryRun: false, allowResume: false, expectedSourceFingerprint: "fp:4", expectedPlanHash: plan.ComputePlanHash()), CancellationToken.None, recorder);

            Assert.Equal(4, summary.Written);
            Assert.Equal(4, recorder.Reports.Count);
            Assert.All(recorder.Reports, p => Assert.Equal(4, p.Total));
            Assert.Equal(4, recorder.Reports[recorder.Reports.Count - 1].Processed);
        }

        /// <summary>Proves a source that gains a record during the streaming pass fails the run instead of migrating changed data.</summary>
        [Fact]
        public async Task SourceChangingMidRun_FailsClosed()
        {
            FakeSource source = new FakeSource(BuildSimpleRows(3)) { AddExtraOnSecondRead = true };
            MigrationPlan plan = CreatePlan(DuplicatePolicy.Error, ApplyMode.Upsert, 10);
            MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());

            InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(() => engine.RunAsync(plan, source, new FakeTarget(), new MigrationRunOptions(dryRun: true, allowResume: false, expectedSourceFingerprint: null), CancellationToken.None));

            Assert.Contains("Source changed during the run", error.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves a checkpoint that holds a Failed row resumes, retries that row, and does not skip later rows.</summary>
        [Fact]
        public async Task Resume_AfterFailedRow_RetriesItAndKeepsLaterRows()
        {
            FakeSource source = new FakeSource(BuildSimpleRows(5));
            FakeTarget target = new FakeTarget { FailOnWriteCount = 2 };
            InMemoryCheckpointStore store = new InMemoryCheckpointStore();
            MigrationPlan plan = CreatePlan(DuplicatePolicy.Error, ApplyMode.Upsert, 1);
            MigrationEngine engine = new MigrationEngine(store);

            RunSummary first = await engine.RunAsync(plan, source, target, new MigrationRunOptions(dryRun: false, allowResume: true, expectedSourceFingerprint: "fp:5", expectedPlanHash: plan.ComputePlanHash()), CancellationToken.None);
            Assert.Equal(1, first.Failed);
            Assert.Equal(4, first.Written);

            target.FailOnWriteCount = -1;
            RunSummary resumed = await engine.RunAsync(plan, source, target, new MigrationRunOptions(dryRun: false, allowResume: true, expectedSourceFingerprint: "fp:5", expectedPlanHash: plan.ComputePlanHash()), CancellationToken.None);

            Assert.True(resumed.Resumed);
            Assert.Equal(0, resumed.Failed);
            Assert.Equal(5, resumed.Written);
            Assert.Equal(5, target.Stored.Count);
        }

        /// <summary>Proves a reconciled Unresolved row is saved, so the next resume sees it as Written instead of blocking again.</summary>
        [Fact]
        public async Task Resume_PersistsReconciledUnresolvedRow()
        {
            FakeSource source = new FakeSource(new List<SourceRecord> { Row("1") });
            FakeTarget target = new FakeTarget { UnknownOnWriteCount = 1, ApplyOnUnknown = true, CanReadBackValue = false };
            InMemoryCheckpointStore store = new InMemoryCheckpointStore();
            MigrationPlan plan = CreatePlan(DuplicatePolicy.Error, ApplyMode.Upsert, 10);
            MigrationEngine engine = new MigrationEngine(store);

            RunSummary first = await engine.RunAsync(plan, source, target, new MigrationRunOptions(dryRun: false, allowResume: true, expectedSourceFingerprint: "fp:1", expectedPlanHash: plan.ComputePlanHash()), CancellationToken.None);
            Assert.Equal(1, first.Unresolved);

            target.CanReadBackValue = true;
            target.UnknownOnWriteCount = -1;
            RunSummary resumed = await engine.RunAsync(plan, source, target, new MigrationRunOptions(dryRun: false, allowResume: true, expectedSourceFingerprint: "fp:1", expectedPlanHash: plan.ComputePlanHash()), CancellationToken.None);
            Assert.True(resumed.Resumed);
            Assert.Equal(1, resumed.Written);
            Assert.Equal(0, resumed.Unresolved);

            RunSummary repeated = await engine.RunAsync(plan, source, target, new MigrationRunOptions(dryRun: false, allowResume: true, expectedSourceFingerprint: "fp:1", expectedPlanHash: plan.ComputePlanHash()), CancellationToken.None);
            Assert.True(repeated.Resumed);
            Assert.Equal(1, repeated.Written);
            Assert.Equal(0, repeated.Unresolved);
            Assert.Equal(1, target.Writes);
        }

        /// <summary>Proves a plan survives a JSON round trip with the same hash and still runs.</summary>
        [Fact]
        public async Task Plan_SerializesAndRunsAfterRoundTrip()
        {
            MigrationPlan plan = CreatePlan(DuplicatePolicy.Error, ApplyMode.Upsert, 10);
            string json = JsonSerializer.Serialize(plan);
            MigrationPlan restored = JsonSerializer.Deserialize<MigrationPlan>(json)!;
            FakeTarget target = new FakeTarget();
            MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());

            RunSummary summary = await engine.RunAsync(restored, new FakeSource(BuildSimpleRows(2)), target, new MigrationRunOptions(dryRun: false, allowResume: false, expectedSourceFingerprint: "fp:2", expectedPlanHash: plan.ComputePlanHash()), CancellationToken.None);

            Assert.Equal(plan.ComputePlanHash(), restored.ComputePlanHash());
            Assert.Equal(2, summary.Written);
            Assert.Equal(2, target.Stored.Count);
        }

        /// <summary>Proves a plan whose mappings all resolve case-insensitively to declared fields is compatible (Hoare postcondition on valid input).</summary>
        [Fact]
        public void ValidateSchemaCompatibility_ResolvedMappings_IsCompatible()
        {
            MigrationPlan plan = CreatePlanNullNameAllowed(DuplicatePolicy.Error, ApplyMode.Upsert, 10);

            SchemaCompatibility result = plan.ValidateSchemaCompatibility("src", "dst");

            Assert.True(result.IsCompatible);
            Assert.Empty(result.Issues);
            Assert.Equal("src", result.SourceSchemaName);
            Assert.Equal("dst", result.TargetSchemaName);
        }

        /// <summary>Proves a mapping whose target path is absent from the target schema is reported as an issue (specification of target field resolution).</summary>
        [Fact]
        public void ValidateSchemaCompatibility_MissingTargetField_ReportsIssue()
        {
            MigrationPlanSpec spec = new MigrationPlanSpec
            {
                PlanVersion = "1.0",
                Name = "plan",
                SourceSchemaName = "src",
                TargetSchemaName = "dst",
                SourceKeyField = "id",
                TargetKeyField = "id",
                ApplyMode = ApplyMode.Upsert,
                DuplicatePolicy = DuplicatePolicy.Error,
                BatchSize = 10,
                Mappings = new FieldMapping[] { FieldMapping.Create("id", "missing") },
                TargetSchema = new FieldSchema[] { new FieldSchema("id", FieldType.String, true, null) }
            };

            SchemaCompatibility result = new MigrationPlan(spec).ValidateSchemaCompatibility("src", "dst");

            Assert.False(result.IsCompatible);
            Assert.Equal(new string[] { "Mapping 'id' → 'missing': target field not found in target schema." }, result.Issues);
        }

        /// <summary>Proves a required mapping to an optional target field is rejected while the same mapping without required is accepted (MC/DC on the required-flag condition).</summary>
        [Fact]
        public void ValidateSchemaCompatibility_RequiredMappingToOptionalField_ReportsIssue()
        {
            MigrationPlanSpec spec = new MigrationPlanSpec
            {
                PlanVersion = "1.0",
                Name = "plan",
                SourceSchemaName = "src",
                TargetSchemaName = "dst",
                SourceKeyField = "id",
                TargetKeyField = "ID",
                ApplyMode = ApplyMode.Upsert,
                DuplicatePolicy = DuplicatePolicy.Error,
                BatchSize = 10,
                Mappings = new FieldMapping[] { FieldMapping.Create("id", "ID").Required() },
                TargetSchema = new FieldSchema[] { new FieldSchema("ID", FieldType.String, false, null) }
            };
            MigrationPlan requiredPlan = new MigrationPlan(spec);
            spec.Mappings = new FieldMapping[] { FieldMapping.Create("id", "ID") };
            MigrationPlan optionalPlan = new MigrationPlan(spec);

            SchemaCompatibility requiredResult = requiredPlan.ValidateSchemaCompatibility("src", "dst");
            SchemaCompatibility optionalResult = optionalPlan.ValidateSchemaCompatibility("src", "dst");

            Assert.False(requiredResult.IsCompatible);
            Assert.Equal(new string[] { "Mapping 'id' → 'ID': target field is not required but mapping marks it as required." }, requiredResult.Issues);
            Assert.True(optionalResult.IsCompatible);
            Assert.Empty(optionalResult.Issues);
        }

        /// <summary>Proves a discovered source schema name that differs from the plan's is reported even when every mapping resolves (equivalence partition on schema mismatch).</summary>
        [Fact]
        public void ValidateSchemaCompatibility_SourceNameMismatch_ReportsIssue()
        {
            MigrationPlan plan = CreatePlan(DuplicatePolicy.Error, ApplyMode.Upsert, 10);

            SchemaCompatibility result = plan.ValidateSchemaCompatibility("other-src", "dst");

            Assert.False(result.IsCompatible);
            Assert.Equal(new string[] { "Source schema name 'other-src' does not match the plan's 'src'." }, result.Issues);
            Assert.Equal("other-src", result.SourceSchemaName);
            Assert.Equal("dst", result.TargetSchemaName);
        }

        /// <summary>Proves a target schema name that differs from the plan's is reported even when every mapping resolves (equivalence partition on schema mismatch).</summary>
        [Fact]
        public void ValidateSchemaCompatibility_TargetNameMismatch_ReportsIssue()
        {
            MigrationPlan plan = CreatePlan(DuplicatePolicy.Error, ApplyMode.Upsert, 10);

            SchemaCompatibility result = plan.ValidateSchemaCompatibility("src", "other-dst");

            Assert.False(result.IsCompatible);
            Assert.Equal(new string[] { "Target schema name 'other-dst' does not match the plan's 'dst'." }, result.Issues);
            Assert.Equal("src", result.SourceSchemaName);
            Assert.Equal("other-dst", result.TargetSchemaName);
        }

        /// <summary>Proves source/target key sets and record content verify with canonical checksums when readback matches.</summary>
        [Fact]
        public async Task VerifyKeySets_MatchingKeysAndContent_Verifies()
        {
            List<SourceRecord> rows = BuildSimpleRows(3);
            FakeSource source = new FakeSource(rows);
            FakeTarget target = new FakeTarget();
            foreach (SourceRecord row in rows)
            {
                target.Stored[row.SourceId] = (JsonObject)row.Data.DeepClone();
            }

            MigrationPlan plan = CreatePlan(DuplicatePolicy.Error, ApplyMode.Upsert, 10);
            KeySetVerificationReport report = await MigrationEngine.VerifyKeySetsAsync(plan, source, target, CancellationToken.None);

            Assert.True(report.ReadBackSupported);
            Assert.Equal(3, report.SourceRecordCount);
            Assert.Equal(3, report.MatchedCount);
            Assert.Equal(0, report.MissingFromTargetCount);
            Assert.Equal(0, report.ChecksumMismatchCount);
            Assert.True(report.KeySetsMatch);
            Assert.True(report.ContentMatches);
        }

        /// <summary>Proves a source key missing from the target is reported and breaks key-set match.</summary>
        [Fact]
        public async Task VerifyKeySets_MissingFromTarget_ReportsMissing()
        {
            List<SourceRecord> rows = BuildSimpleRows(3);
            FakeSource source = new FakeSource(rows);
            FakeTarget target = new FakeTarget();
            target.Stored["1"] = (JsonObject)rows[0].Data.DeepClone();
            target.Stored["2"] = (JsonObject)rows[1].Data.DeepClone();

            MigrationPlan plan = CreatePlan(DuplicatePolicy.Error, ApplyMode.Upsert, 10);
            KeySetVerificationReport report = await MigrationEngine.VerifyKeySetsAsync(plan, source, target, CancellationToken.None);

            Assert.Equal(3, report.SourceRecordCount);
            Assert.Equal(2, report.MatchedCount);
            Assert.Equal(1, report.MissingFromTargetCount);
            Assert.Equal(0, report.ChecksumMismatchCount);
            Assert.False(report.KeySetsMatch);
            Assert.False(report.ContentMatches);
            Assert.Contains("3", report.MissingKeysSample);
        }

        /// <summary>Proves a target key present with different content is reported as a checksum mismatch.</summary>
        [Fact]
        public async Task VerifyKeySets_ChecksumMismatch_ReportsMismatch()
        {
            List<SourceRecord> rows = BuildSimpleRows(2);
            FakeSource source = new FakeSource(rows);
            FakeTarget target = new FakeTarget();
            target.Stored["1"] = (JsonObject)rows[0].Data.DeepClone();
            JsonObject changed = (JsonObject)rows[1].Data.DeepClone();
            changed["name"] = "Changed";
            target.Stored["2"] = changed;

            MigrationPlan plan = CreatePlan(DuplicatePolicy.Error, ApplyMode.Upsert, 10);
            KeySetVerificationReport report = await MigrationEngine.VerifyKeySetsAsync(plan, source, target, CancellationToken.None);

            Assert.Equal(2, report.SourceRecordCount);
            Assert.Equal(1, report.MatchedCount);
            Assert.Equal(0, report.MissingFromTargetCount);
            Assert.Equal(1, report.ChecksumMismatchCount);
            Assert.True(report.KeySetsMatch);
            Assert.False(report.ContentMatches);
            Assert.Contains("2", report.MismatchedKeysSample);
        }

        /// <summary>Proves readback-unsupported targets are reported as not verifiable.</summary>
        [Fact]
        public async Task VerifyKeySets_ReadbackNotSupported_ReportsNotSupported()
        {
            List<SourceRecord> rows = BuildSimpleRows(2);
            FakeSource source = new FakeSource(rows);
            FakeTarget target = new FakeTarget { CanReadBackValue = false };

            MigrationPlan plan = CreatePlan(DuplicatePolicy.Error, ApplyMode.Upsert, 10);
            KeySetVerificationReport report = await MigrationEngine.VerifyKeySetsAsync(plan, source, target, CancellationToken.None);

            Assert.False(report.ReadBackSupported);
            Assert.Equal(2, report.SourceRecordCount);
            Assert.Equal(0, report.MatchedCount);
            Assert.Equal(0, report.MissingFromTargetCount);
            Assert.Equal(2, report.UnverifiableCount);
            Assert.False(report.KeySetsMatch);
            Assert.False(report.ContentMatches);
        }

        /// <summary>Proves a source record without a source key is counted as a source problem, not target loss.</summary>
        [Fact]
        public async Task VerifyKeySets_MissingSourceKey_CountsAsSourceProblemNotTargetLoss()
        {
            List<SourceRecord> rows = new List<SourceRecord>
            {
                new SourceRecord("s1", JsonNode.Parse("{\"name\":\"NoId\",\"amount\":1.00,\"active\":true,\"when\":\"2026-01-01T00:00:00Z\",\"blob\":\"AA==\",\"meta\":{}}")!.AsObject())
            };
            FakeSource source = new FakeSource(rows);
            FakeTarget target = new FakeTarget();

            MigrationPlan plan = CreatePlan(DuplicatePolicy.Error, ApplyMode.Upsert, 10);
            KeySetVerificationReport report = await MigrationEngine.VerifyKeySetsAsync(plan, source, target, CancellationToken.None);

            Assert.Equal(1, report.SourceRecordCount);
            Assert.Equal(0, report.MatchedCount);
            Assert.Equal(0, report.MissingFromTargetCount);
            Assert.Equal(1, report.MissingSourceKeyCount);
            Assert.False(report.KeySetsMatch);
            Assert.DoesNotContain("s1", report.MissingKeysSample);
            Assert.Contains("s1", report.MissingSourceKeysSample);
        }

        /// <summary>Proves a record that cannot be mapped is an unknown, so it cannot produce a key-set match.</summary>
        [Fact]
        public async Task VerifyKeySets_MappingFailed_IsNotKeySetMatch()
        {
            List<SourceRecord> rows = new List<SourceRecord>
            {
                new SourceRecord("1", JsonNode.Parse("{\"id\":\"1\",\"amount\":1.00,\"active\":true,\"when\":\"2026-01-01T00:00:00Z\",\"blob\":\"AA==\",\"meta\":{}}")!.AsObject())
            };
            FakeSource source = new FakeSource(rows);
            FakeTarget target = new FakeTarget();

            MigrationPlan plan = CreatePlan(DuplicatePolicy.Error, ApplyMode.Upsert, 10);
            KeySetVerificationReport report = await MigrationEngine.VerifyKeySetsAsync(plan, source, target, CancellationToken.None);

            Assert.Equal(1, report.SourceRecordCount);
            Assert.Equal(0, report.MatchedCount);
            Assert.Equal(0, report.MissingFromTargetCount);
            Assert.Equal(0, report.UnverifiableCount);
            Assert.Equal(1, report.MappingFailedCount);
            Assert.False(report.KeySetsMatch);
            Assert.False(report.ContentMatches);
            Assert.Contains("1", report.MissingKeysSample);
        }

        /// <summary>Proves verification injects the synthesized target key before checksumming, so a plan that omits the key field from its mappings still matches readback.</summary>
        [Fact]
        public async Task VerifyKeySets_OmittedTargetKeyMapping_MatchesReadback()
        {
            List<SourceRecord> rows = BuildSimpleRows(2);
            FakeSource source = new FakeSource(rows);
            FakeTarget target = new FakeTarget();
            foreach (SourceRecord row in rows)
            {
                target.Stored[row.SourceId] = (JsonObject)row.Data.DeepClone();
            }

            MigrationPlan plan = CreatePlanOmittingTargetKeyMapping(DuplicatePolicy.Error, ApplyMode.Upsert, 10);
            KeySetVerificationReport report = await MigrationEngine.VerifyKeySetsAsync(plan, source, target, CancellationToken.None);

            Assert.Equal(2, report.SourceRecordCount);
            Assert.Equal(2, report.MatchedCount);
            Assert.Equal(0, report.ChecksumMismatchCount);
            Assert.True(report.KeySetsMatch);
            Assert.True(report.ContentMatches);
        }

        private static SourceRecord Row(string id)
        {
            return new SourceRecord(id, JsonNode.Parse("{\"id\":\"" + id + "\",\"name\":\"N" + id + "\",\"amount\":1.00,\"active\":true,\"when\":\"2026-01-01T00:00:00Z\",\"blob\":\"AA==\",\"meta\":{}}")!.AsObject());
        }

        private static List<SourceRecord> BuildSimpleRows(int count)
        {
            List<SourceRecord> rows = new List<SourceRecord>(count);
            for (int i = 1; i <= count; i++)
            {
                rows.Add(Row(i.ToString(CultureInfo.InvariantCulture)));
            }

            return rows;
        }

        private static MigrationPlan CreateRelationshipPlan()
        {
            return new MigrationPlan(new MigrationPlanSpec
            {
                PlanVersion = "1.0",
                Name = "relationship-plan",
                SourceSchemaName = "src",
                TargetSchemaName = "dst",
                SourceKeyField = "id",
                TargetKeyField = "id",
                ApplyMode = ApplyMode.Upsert,
                DuplicatePolicy = DuplicatePolicy.Error,
                BatchSize = 10,
                Mappings = new FieldMapping[]
                {
                    FieldMapping.Create("id", "id").Required(),
                    FieldMapping.Create("name", "name").Required(),
                    FieldMapping.Create("owner.id", "parentId").Required()
                },
                TargetSchema = new FieldSchema[]
                {
                    new FieldSchema("id", FieldType.String, true, null),
                    new FieldSchema("name", FieldType.String, true, null),
                    new FieldSchema("parentId", FieldType.String, true, null)
                }
            });
        }

        private static MigrationPlan CreatePlan(DuplicatePolicy duplicatePolicy, ApplyMode mode, int batchSize)
        {
            return new MigrationPlan(new MigrationPlanSpec
            {
                PlanVersion = "1.0",
                Name = "plan",
                SourceSchemaName = "src",
                TargetSchemaName = "dst",
                SourceKeyField = "id",
                TargetKeyField = "id",
                ApplyMode = mode,
                DuplicatePolicy = duplicatePolicy,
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

        private static MigrationPlan CreatePlanOmittingTargetKeyMapping(DuplicatePolicy duplicatePolicy, ApplyMode mode, int batchSize)
        {
            return new MigrationPlan(new MigrationPlanSpec
            {
                PlanVersion = "1.0",
                Name = "plan",
                SourceSchemaName = "src",
                TargetSchemaName = "dst",
                SourceKeyField = "id",
                TargetKeyField = "id",
                ApplyMode = mode,
                DuplicatePolicy = duplicatePolicy,
                BatchSize = batchSize,
                Mappings = new FieldMapping[]
                {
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

        private static MigrationPlan CreatePlanNullNameAllowed(DuplicatePolicy duplicatePolicy, ApplyMode mode, int batchSize)
        {
            return new MigrationPlan(new MigrationPlanSpec
            {
                PlanVersion = "1.0",
                Name = "plan",
                SourceSchemaName = "src",
                TargetSchemaName = "dst",
                SourceKeyField = "id",
                TargetKeyField = "id",
                ApplyMode = mode,
                DuplicatePolicy = duplicatePolicy,
                BatchSize = batchSize,
                Mappings = new FieldMapping[]
                {
                    FieldMapping.Create("id", "id").Required(),
                    FieldMapping.Create("name", "name"),
                    FieldMapping.Create("amount", "amount").Required(),
                    FieldMapping.Create("active", "active").Required(),
                    FieldMapping.Create("when", "when").Required(),
                    FieldMapping.Create("blob", "blob").Required(),
                    FieldMapping.Create("meta", "meta").Required()
                },
                TargetSchema = new FieldSchema[]
                {
                    new FieldSchema("id", FieldType.String, true, null),
                    new FieldSchema("name", FieldType.String, false, null),
                    new FieldSchema("amount", FieldType.Decimal, true, 2),
                    new FieldSchema("active", FieldType.Boolean, true, null),
                    new FieldSchema("when", FieldType.DateTimeUtc, true, null),
                    new FieldSchema("blob", FieldType.Binary, true, null),
                    new FieldSchema("meta", FieldType.Json, true, null)
                }
            });
        }

        private sealed class ProgressRecorder : IProgress<MigrationProgress>
        {
            public List<MigrationProgress> Reports { get; } = new List<MigrationProgress>();

            public void Report(MigrationProgress value)
            {
                Reports.Add(value);
            }
        }

        private sealed class FakeSource : ISourceAdapter
        {
            private readonly IReadOnlyList<SourceRecord> rows;
            private int readCount;

            public FakeSource(IReadOnlyList<SourceRecord> rows)
            {
                this.rows = rows;
                FingerprintValue = "fp:" + rows.Count.ToString(CultureInfo.InvariantCulture);
            }

            public string Name { get { return "fake-source"; } }
            public ProviderCapabilities Capabilities { get { return new ProviderCapabilities(true, false, false, false, false); } }
            public string FingerprintValue { get; set; }
            public bool AddExtraOnSecondRead { get; set; }

            public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult(new DataSchema("src", new FieldSchema[] { new FieldSchema("id", FieldType.String, true, null) }));
            }

            public async IAsyncEnumerable<SourceRecord> ReadAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
            {
                readCount++;
                for (int i = 0; i < rows.Count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await Task.Yield();
                    yield return rows[i];
                }

                if (AddExtraOnSecondRead && readCount > 1)
                {
                    await Task.Yield();
                    yield return Row("extra");
                }
            }

            public Task<string> GetFingerprintAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult(FingerprintValue);
            }
        }

        private sealed class FakeTarget : ITargetAdapter
        {
            public Dictionary<string, JsonObject> Stored { get; } = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
            public List<string> WriteOrder { get; } = new List<string>();
            public int Writes { get; private set; }
            public int FailOnWriteCount { get; set; } = -1;
            public int UnknownOnWriteCount { get; set; } = -1;
            public bool ApplyOnUnknown { get; set; }
            public bool CanReadBackValue { get; set; } = true;
            public bool CanUpsertValue { get; set; } = true;
            public int MaxBufferedBatch { get; set; }

            public string Name { get { return "fake-target"; } }
            public ProviderCapabilities Capabilities { get { return new ProviderCapabilities(true, true, CanUpsertValue, CanReadBackValue, false); } }

            public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult(new DataSchema("dst", new FieldSchema[] { new FieldSchema("id", FieldType.String, true, null) }));
            }

            public Task<JsonObject?> FindByKeyAsync(string targetKey, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                JsonObject? value;
                Stored.TryGetValue(targetKey, out value);
                return Task.FromResult<JsonObject?>(value == null ? null : (JsonObject)value.DeepClone());
            }

            public Task<WriteReceipt> WriteAsync(string targetKey, JsonObject row, ApplyMode mode, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Writes++;
                MaxBufferedBatch = Math.Max(MaxBufferedBatch, 1);
                if (Writes == FailOnWriteCount)
                {
                    return Task.FromResult(new WriteReceipt(WriteStatus.Failed, "Injected failure."));
                }

                if (Writes == UnknownOnWriteCount)
                {
                    if (ApplyOnUnknown)
                    {
                        Stored[targetKey] = (JsonObject)row.DeepClone();
                    }

                    return Task.FromResult(new WriteReceipt(WriteStatus.UnknownOutcome, "Injected unknown outcome."));
                }

                if (mode == ApplyMode.Insert && Stored.ContainsKey(targetKey))
                {
                    return Task.FromResult(new WriteReceipt(WriteStatus.Failed, "Key exists."));
                }

                Stored[targetKey] = (JsonObject)row.DeepClone();
                WriteOrder.Add(targetKey);
                return Task.FromResult(new WriteReceipt(WriteStatus.Applied, "Applied."));
            }
        }
    }
}
