// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.DataMapper;
using AnointedAutomation.ETL;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Tests for declarative data quality gates and drift thresholds.</summary>
    public sealed class QualityGateTests
    {
        /// <summary>Proves missing parent foreign keys are reported as block findings with counts and no target writes occur.</summary>
        [Fact]
        public async Task ForeignKeyMissingParent_BlocksAndWritesNothing()
        {
            List<SourceRecord> customers = new List<SourceRecord> { Customer("C1"), Customer("C2") };
            List<SourceRecord> orders = new List<SourceRecord> { Order("O1", "C1", 10m, "USD", "2026-01-01T00:00:00Z", "A"), Order("O2", "C9", 20m, "USD", "2026-01-01T00:00:00Z", "A") };
            HashSet<string> customerIds = new HashSet<string>(customers.Select(c => c.SourceId), StringComparer.Ordinal);
            QualityGateRule rule = new QualityGateRule(new QualityGateRuleSpec
            {
                Name = "orders.customer.exists",
                Phase = QualityGatePhase.PreLoad,
                Action = QualityGateAction.Block,
                Kind = QualityCheckKind.ForeignKeyExists,
                Field = "customerId",
                ReferenceKeys = customerIds.ToArray(),
                MaxViolations = 0,
                MaxExamples = 2
            });
            FakeTarget target = new FakeTarget();
            MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());

            RunSummary summary = await MigrationQualityExtensions.RunWithQualityGatesAsync(engine, OrderPlan(), new FakeSource(orders, "fp-orders"), target, ApplyOptions("fp-orders"), new QualityGateRule[] { rule }, CancellationToken.None);

            Assert.Equal(1, summary.Failed);
            Assert.Equal(0, summary.Written);
            Assert.Equal(0, target.Writes);
            Assert.Equal("fp-orders", summary.SourceFingerprint);
            RowResult blocked = Assert.Single(summary.Rows, r => string.Equals(r.ReasonCode, "foreign-key-violation", StringComparison.Ordinal));
            JsonObject evidence = blocked.Evidence ?? throw new InvalidOperationException("Evidence missing.");
            Assert.Equal(1, evidence["violations"]!.GetValue<int>());
            Assert.Equal(2, evidence["denominator"]!.GetValue<int>());
        }

        /// <summary>Proves duplicate keys, unexpected columns, changed nullability/type, stale snapshot, wrong totals/currency are detected with deterministic findings.</summary>
        [Fact]
        public void SyntheticFixtures_DetectDataQualityIssues()
        {
            List<SourceRecord> rows = new List<SourceRecord>
            {
                Order("O1", "C1", 10m, "USD", "2026-01-01T00:00:00Z", "A", 10m, 0m, 0m),
                Order("O1", "C1", 10m, "USD", "2026-01-01T00:00:00Z", "A", 10m, 0m, 0m),
                Order("O2", "C2", 5m, "EUR", "2020-01-01T00:00:00Z", "A", 4m, 0m, 0m, true),
                Order("O3", "C3", null, "USD", "2026-01-10T00:00:00Z", "Z", 1m, 1m, 1m)
            };

            IReadOnlyList<QualityGateRule> rules = new QualityGateRule[]
            {
                Rule(new QualityGateRuleSpec { Name = "order.id.unique", Phase = QualityGatePhase.PreLoad, Action = QualityGateAction.Quarantine, Kind = QualityCheckKind.Unique, Field = "id", MaxViolations = 0, MaxExamples = 1 }),
                Rule(new QualityGateRuleSpec { Name = "order.amount.required", Phase = QualityGatePhase.PreLoad, Action = QualityGateAction.Block, Kind = QualityCheckKind.NotNull, Field = "amount", MaxViolations = 0, MaxExamples = 1 }),
                Rule(new QualityGateRuleSpec { Name = "order.currency.allowed", Phase = QualityGatePhase.PreLoad, Action = QualityGateAction.Block, Kind = QualityCheckKind.AcceptedValues, Field = "currency", AcceptedValues = new string[] { "USD" }, MaxViolations = 0, MaxExamples = 2 }),
                Rule(new QualityGateRuleSpec { Name = "order.total.consistent", Phase = QualityGatePhase.PreLoad, Action = QualityGateAction.Block, Kind = QualityCheckKind.CrossField, Field = "amount", OtherField = "netPlusTax", Comparison = QualityComparison.Equal, MaxViolations = 0, MaxExamples = 2 }),
                Rule(new QualityGateRuleSpec { Name = "order.snapshot.fresh", Phase = QualityGatePhase.PreLoad, Action = QualityGateAction.Block, Kind = QualityCheckKind.Freshness, Field = "updatedAt", ExpectedString = "2026-01-15T00:00:00Z", MaxInt = 30, MaxViolations = 0, MaxExamples = 2 }),
                Rule(new QualityGateRuleSpec { Name = "order.schema.expected", Phase = QualityGatePhase.PreLoad, Action = QualityGateAction.Block, Kind = QualityCheckKind.SchemaFingerprint, ExpectedString = "expected-fp", BaselineVersion = "2026-01-baseline", MaxViolations = 0, MaxExamples = 0 }),
                Rule(new QualityGateRuleSpec { Name = "order.newColumn.drift", Phase = QualityGatePhase.PreLoad, Action = QualityGateAction.Warn, Kind = QualityCheckKind.NotNull, Field = "newColumn", MaxViolations = 2, MaxExamples = 1 }),
                Rule(new QualityGateRuleSpec { Name = "order.amount.nullRatio", Phase = QualityGatePhase.PreLoad, Action = QualityGateAction.Block, Kind = QualityCheckKind.NullRatio, Field = "amount", MaxDecimal = 0.10m, MaxViolations = 0, MaxExamples = 0 })
            };

            QualityGateReport report = QualityGateEvaluator.Evaluate(rules, rows, QualityGatePhase.PreLoad, "observed-fp");

            Assert.True(report.HasBlockingFailure);
            Assert.Contains(report.Findings, f => string.Equals(f.GateName, "order.id.unique", StringComparison.Ordinal) && f.Action == QualityGateAction.Quarantine);
            Assert.Contains(report.Findings, f => string.Equals(f.GateName, "order.amount.required", StringComparison.Ordinal) && string.Equals(f.ReasonCode, "not-null-violation", StringComparison.Ordinal));
            Assert.Contains(report.Findings, f => string.Equals(f.GateName, "order.currency.allowed", StringComparison.Ordinal) && f.ViolationCount == 1);
            Assert.Contains(report.Findings, f => string.Equals(f.GateName, "order.total.consistent", StringComparison.Ordinal) && f.ViolationCount == 1);
            Assert.Contains(report.Findings, f => string.Equals(f.GateName, "order.snapshot.fresh", StringComparison.Ordinal));
            QualityGateFinding drift = Assert.Single(report.Findings, f => string.Equals(f.GateName, "order.schema.expected", StringComparison.Ordinal));
            Assert.Equal("schema-drift-detected", drift.ReasonCode);
            Assert.Equal("2026-01-baseline", drift.Evidence!["baselineVersion"]!.GetValue<string>());
            Assert.DoesNotContain(report.Findings, f => string.Equals(f.ReasonCode, "not-a-number", StringComparison.Ordinal));
            Assert.Contains(report.Findings, f => string.Equals(f.GateName, "order.amount.nullRatio", StringComparison.Ordinal) && string.Equals(f.ReasonCode, "null-ratio-drift", StringComparison.Ordinal));
        }

        /// <summary>Proves warn, quarantine and block actions are distinguished and block prevents writes.</summary>
        [Fact]
        public async Task Actions_WarnQuarantineBlock_AreDistinct()
        {
            List<SourceRecord> rows = new List<SourceRecord> { Order("O1", "C1", 10m, "EUR", "2026-01-01T00:00:00Z", "A") };
            QualityGateRule warn = Rule(new QualityGateRuleSpec { Name = "warn.currency", Phase = QualityGatePhase.PreLoad, Action = QualityGateAction.Warn, Kind = QualityCheckKind.AcceptedValues, Field = "currency", AcceptedValues = new string[] { "USD" }, MaxViolations = 0 });
            QualityGateRule quarantine = Rule(new QualityGateRuleSpec { Name = "quarantine.currency", Phase = QualityGatePhase.PreLoad, Action = QualityGateAction.Quarantine, Kind = QualityCheckKind.AcceptedValues, Field = "currency", AcceptedValues = new string[] { "USD" }, MaxViolations = 0 });
            QualityGateRule block = Rule(new QualityGateRuleSpec { Name = "block.currency", Phase = QualityGatePhase.PreLoad, Action = QualityGateAction.Block, Kind = QualityCheckKind.AcceptedValues, Field = "currency", AcceptedValues = new string[] { "USD" }, MaxViolations = 0 });

            QualityGateReport warnReport = QualityGateEvaluator.Evaluate(new QualityGateRule[] { warn }, rows, QualityGatePhase.PreLoad, "fp");
            QualityGateReport quarantineReport = QualityGateEvaluator.Evaluate(new QualityGateRule[] { quarantine }, rows, QualityGatePhase.PreLoad, "fp");
            QualityGateReport blockReport = QualityGateEvaluator.Evaluate(new QualityGateRule[] { block }, rows, QualityGatePhase.PreLoad, "fp");

            Assert.False(warnReport.HasBlockingFailure);
            Assert.True(warnReport.HasWarnings);
            Assert.False(quarantineReport.HasBlockingFailure);
            Assert.True(quarantineReport.HasWarnings);
            Assert.True(blockReport.HasBlockingFailure);

            FakeTarget target = new FakeTarget();
            RunSummary blocked = await MigrationQualityExtensions.RunWithQualityGatesAsync(new MigrationEngine(new InMemoryCheckpointStore()), OrderPlan(), new FakeSource(rows, "fp"), target, ApplyOptions("fp"), new QualityGateRule[] { block }, CancellationToken.None);
            Assert.Equal(0, target.Writes);
            Assert.Equal(0, blocked.Written);
        }

        /// <summary>Proves threshold boundary, seasonality bounds, and zero-row source are deterministic.</summary>
        [Fact]
        public void ThresholdBoundary_SeasonalityAndZeroRows_AreDeterministic()
        {
            List<SourceRecord> seasonal = new List<SourceRecord>();
            for (int i = 0; i < 100; i++)
            {
                seasonal.Add(Order("S" + i.ToString(CultureInfo.InvariantCulture), "C1", 1m, "USD", "2026-01-01T00:00:00Z", "A"));
            }

            QualityGateRule atBoundary = Rule(new QualityGateRuleSpec { Name = "rows.boundary", Phase = QualityGatePhase.PreLoad, Action = QualityGateAction.Block, Kind = QualityCheckKind.RowCount, MinInt = 90, MaxInt = 110, MaxViolations = 0 });
            QualityGateRule belowBoundary = Rule(new QualityGateRuleSpec { Name = "rows.low", Phase = QualityGatePhase.PreLoad, Action = QualityGateAction.Block, Kind = QualityCheckKind.RowCount, MinInt = 101, MaxInt = 110, MaxViolations = 0 });
            QualityGateRule zeroRows = Rule(new QualityGateRuleSpec { Name = "rows.zero", Phase = QualityGatePhase.PreLoad, Action = QualityGateAction.Block, Kind = QualityCheckKind.RowCount, MinInt = 1, MaxInt = 1000, MaxViolations = 0 });

            QualityGateReport ok = QualityGateEvaluator.Evaluate(new QualityGateRule[] { atBoundary }, seasonal, QualityGatePhase.PreLoad, "fp");
            QualityGateReport bad = QualityGateEvaluator.Evaluate(new QualityGateRule[] { belowBoundary }, seasonal, QualityGatePhase.PreLoad, "fp");
            QualityGateReport empty = QualityGateEvaluator.Evaluate(new QualityGateRule[] { zeroRows }, new List<SourceRecord>(), QualityGatePhase.PreLoad, "fp");

            Assert.Empty(ok.Findings);
            Assert.Single(bad.Findings);
            Assert.Equal("row-count-out-of-bounds", bad.Findings[0].ReasonCode);
            Assert.Equal("zero-row-source", empty.Findings[0].ReasonCode);
        }

        /// <summary>Proves bounded examples and that findings do not contain raw business values.</summary>
        [Fact]
        public void Findings_AreBoundedAndDoNotLeakRawValues()
        {
            List<SourceRecord> rows = new List<SourceRecord>();
            for (int i = 0; i < 20; i++)
            {
                rows.Add(Order("O" + i.ToString(CultureInfo.InvariantCulture), "C-SECRET-" + i.ToString(CultureInfo.InvariantCulture), 1m, "USD", "2026-01-01T00:00:00Z", "A"));
            }

            QualityGateRule rule = Rule(new QualityGateRuleSpec { Name = "fk", Phase = QualityGatePhase.PreLoad, Action = QualityGateAction.Block, Kind = QualityCheckKind.ForeignKeyExists, Field = "customerId", ReferenceKeys = new string[] { "OTHER" }, MaxViolations = 0, MaxExamples = 3 });
            QualityGateReport report = QualityGateEvaluator.Evaluate(new QualityGateRule[] { rule }, rows, QualityGatePhase.PreLoad, "fp");
            QualityGateFinding finding = Assert.Single(report.Findings);
            string json = System.Text.Json.JsonSerializer.Serialize(finding);

            Assert.Equal(3, finding.Evidence!["examples"]!.AsArray().Count);
            Assert.DoesNotContain("C-SECRET-", json, StringComparison.Ordinal);
            Assert.DoesNotContain("USD", json, StringComparison.Ordinal);
            Assert.Contains("violations", json, StringComparison.Ordinal);
        }

        /// <summary>Proves a quarantine gate finding ends violating rows as Quarantined and writes only unaffected rows.</summary>
        [Fact]
        public async Task QuarantineGate_QuarantinesViolatingRowsAndSkipsWrites()
        {
            List<SourceRecord> rows = new List<SourceRecord>
            {
                Order("O1", "C1", 10m, "EUR", "2026-01-01T00:00:00Z", "A", 10m, 0m, 0m),
                Order("O2", "C2", 20m, "USD", "2026-01-01T00:00:00Z", "A", 20m, 0m, 0m)
            };
            QualityGateRule rule = Rule(new QualityGateRuleSpec { Name = "currency.quarantine", Phase = QualityGatePhase.PreLoad, Action = QualityGateAction.Quarantine, Kind = QualityCheckKind.AcceptedValues, Field = "currency", AcceptedValues = new string[] { "USD" }, MaxViolations = 0, MaxExamples = 1 });
            FakeTarget target = new FakeTarget();
            FakeSource source = new FakeSource(rows, "fp-q");

            RunSummary summary = await MigrationQualityExtensions.RunWithQualityGatesAsync(new MigrationEngine(new InMemoryCheckpointStore()), OrderPlan(), source, target, ApplyOptions("fp-q"), new QualityGateRule[] { rule }, CancellationToken.None);

            Assert.Equal(1, summary.Quarantined);
            Assert.Equal(1, summary.Written);
            Assert.Equal(1, target.Writes);
            Assert.Equal(1, source.Reads);
            RowResult quarantined = Assert.Single(summary.Rows, r => r.Outcome == RowOutcome.Quarantined);
            Assert.Equal("O1", quarantined.SourceId);
        }

        /// <summary>Proves post-load rules are evaluated after writes over the written rows and report a finding without rollback.</summary>
        [Fact]
        public async Task PostLoadGate_IsEvaluatedAfterWrites()
        {
            List<SourceRecord> rows = new List<SourceRecord> { Order("O1", "C1", 10m, "USD", "2026-01-01T00:00:00Z", "A", 10m, 0m, 0m) };
            QualityGateRule rule = Rule(new QualityGateRuleSpec { Name = "rows.zero.postload", Phase = QualityGatePhase.PostLoad, Action = QualityGateAction.Block, Kind = QualityCheckKind.RowCount, MinInt = 2, MaxInt = 10, MaxViolations = 0 });
            FakeTarget target = new FakeTarget();

            RunSummary summary = await MigrationQualityExtensions.RunWithQualityGatesAsync(new MigrationEngine(new InMemoryCheckpointStore()), OrderPlan(), new FakeSource(rows, "fp-post"), target, ApplyOptions("fp-post"), new QualityGateRule[] { rule }, CancellationToken.None);

            Assert.Equal(1, target.Writes);
            Assert.Equal(1, summary.Written);
            Assert.Equal(0, summary.Failed);
            Assert.Equal("fp-post", summary.SourceFingerprint);
            Assert.NotNull(summary.QualityGateReport);
            Assert.Equal(QualityGatePhase.PostLoad, summary.QualityGateReport.Phase);
            Assert.True(summary.QualityGateReport.HasBlockingFailure);
            QualityGateFinding finding = Assert.Single(summary.QualityGateReport.Findings);
            Assert.Equal("rows.zero.postload", finding.GateName);
            Assert.Equal("row-count-out-of-bounds", finding.ReasonCode);
        }

        /// <summary>Proves post-load rules evaluate the written target rows rather than the source rows.</summary>
        [Fact]
        public async Task PostLoadGate_EvaluatesWrittenTargetRows()
        {
            List<SourceRecord> rows = new List<SourceRecord> { Order("O1", "C1", 10m, "USD", "2026-01-01T00:00:00Z", "A", 10m, 0m, 0m) };
            QualityGateRule rule = Rule(new QualityGateRuleSpec { Name = "settled.currency.required", Phase = QualityGatePhase.PostLoad, Action = QualityGateAction.Block, Kind = QualityCheckKind.NotNull, Field = "settledCurrency", MaxViolations = 0 });
            MigrationPlan plan = PostLoadTargetPlan();
            FakeTarget target = new FakeTarget();
            MigrationRunOptions options = new MigrationRunOptions(false, true, "fp-post-target", plan.ComputePlanHash());

            RunSummary summary = await MigrationQualityExtensions.RunWithQualityGatesAsync(new MigrationEngine(new InMemoryCheckpointStore()), plan, new FakeSource(rows, "fp-post-target"), target, options, new QualityGateRule[] { rule }, CancellationToken.None);

            Assert.Equal(1, target.Writes);
            Assert.Equal(1, summary.Written);
            Assert.NotNull(summary.QualityGateReport);
            Assert.Equal(QualityGatePhase.PostLoad, summary.QualityGateReport.Phase);
            Assert.Empty(summary.QualityGateReport.Findings);
        }

        /// <summary>Proves pre-load quarantine and a post-load target check both apply in one run without cross-phase leakage.</summary>
        [Fact]
        public async Task PreLoadAndPostLoadRules_ArePhaseSeparatedAndTargetAware()
        {
            List<SourceRecord> rows = new List<SourceRecord>
            {
                Order("O1", "C1", 10m, "USD", "2026-01-01T00:00:00Z", "A", 10m, 0m, 0m),
                Order("O2", "C2", 20m, "EUR", "2026-01-01T00:00:00Z", "A", 20m, 0m, 0m)
            };
            QualityGateRule preLoadQuarantine = Rule(new QualityGateRuleSpec { Name = "currency.preload.quarantine", Phase = QualityGatePhase.PreLoad, Action = QualityGateAction.Quarantine, Kind = QualityCheckKind.AcceptedValues, Field = "currency", AcceptedValues = new string[] { "USD" }, MaxViolations = 0, MaxExamples = 1 });
            QualityGateRule postLoadTarget = Rule(new QualityGateRuleSpec { Name = "settled.postload.required", Phase = QualityGatePhase.PostLoad, Action = QualityGateAction.Block, Kind = QualityCheckKind.NotNull, Field = "settledCurrency", MaxViolations = 0 });
            MigrationPlan plan = PostLoadTargetPlan();
            FakeTarget target = new FakeTarget();
            MigrationRunOptions options = new MigrationRunOptions(false, true, "fp-mixed", plan.ComputePlanHash());

            RunSummary summary = await MigrationQualityExtensions.RunWithQualityGatesAsync(new MigrationEngine(new InMemoryCheckpointStore()), plan, new FakeSource(rows, "fp-mixed"), target, options, new QualityGateRule[] { preLoadQuarantine, postLoadTarget }, CancellationToken.None);

            Assert.Equal(1, target.Writes);
            Assert.Equal(1, summary.Written);
            Assert.Equal(1, summary.Quarantined);
            Assert.Equal(0, summary.Failed);
            Assert.NotNull(summary.QualityGateReport);
            Assert.Equal(QualityGatePhase.PostLoad, summary.QualityGateReport.Phase);
            Assert.Empty(summary.QualityGateReport.Findings);
            RowResult quarantined = Assert.Single(summary.Rows, row => row.Outcome == RowOutcome.Quarantined);
            Assert.Equal("O2", quarantined.SourceId);
            RowResult written = Assert.Single(summary.Rows, row => row.Outcome == RowOutcome.Written);
            Assert.Equal("O1", written.SourceId);
        }

        /// <summary>Proves pre-load gate evaluation streams one pass without buffering and adds no extra source read inside a run.</summary>
        [Fact]
        public async Task PreLoadGate_StreamsOnceAndUsesEngineIndexPass()
        {
            List<SourceRecord> rows = new List<SourceRecord>
            {
                Order("O1", "C1", 10m, "USD", "2026-01-01T00:00:00Z", "A", 10m, 0m, 0m),
                Order("O2", "C2", 20m, "USD", "2026-01-01T00:00:00Z", "A", 20m, 0m, 0m)
            };
            QualityGateRule rule = Rule(new QualityGateRuleSpec { Name = "rows.min", Phase = QualityGatePhase.PreLoad, Action = QualityGateAction.Block, Kind = QualityCheckKind.RowCount, MinInt = 5, MaxInt = 10, MaxViolations = 0 });
            FakeSource direct = new FakeSource(rows, "fp-stream");

            QualityGateReport report = await MigrationQualityExtensions.EvaluatePreLoadAsync(OrderPlan(), direct, new QualityGateRule[] { rule }, CancellationToken.None);

            Assert.True(report.HasBlockingFailure);
            Assert.Equal(1, direct.Reads);
            FakeSource runSource = new FakeSource(rows, "fp-stream");
            FakeTarget target = new FakeTarget();
            RunSummary summary = await MigrationQualityExtensions.RunWithQualityGatesAsync(new MigrationEngine(new InMemoryCheckpointStore()), OrderPlan(), runSource, target, ApplyOptions("fp-stream"), new QualityGateRule[] { rule }, CancellationToken.None);
            Assert.Equal(1, summary.Failed);
            Assert.Equal(0, target.Writes);
            Assert.Equal(1, runSource.Reads);
        }

        /// <summary>Proves unique-violation examples are protected source ids, not a literal placeholder.</summary>
        [Fact]
        public void UniqueViolation_ExamplesUseProtectedSourceIds()
        {
            List<SourceRecord> rows = new List<SourceRecord>
            {
                new SourceRecord("R1", new JsonObject { ["id"] = "X" }),
                new SourceRecord("R2", new JsonObject { ["id"] = "X" })
            };
            QualityGateRule rule = Rule(new QualityGateRuleSpec { Name = "id.unique", Phase = QualityGatePhase.PreLoad, Action = QualityGateAction.Block, Kind = QualityCheckKind.Unique, Field = "id", MaxViolations = 0, MaxExamples = 2 });

            QualityGateReport report = QualityGateEvaluator.Evaluate(new QualityGateRule[] { rule }, rows, QualityGatePhase.PreLoad, "fp");

            QualityGateFinding finding = Assert.Single(report.Findings);
            JsonArray examples = finding.Evidence!["examples"]!.AsArray();
            JsonNode? example = Assert.Single(examples);
            Assert.Equal("R2", example!.GetValue<string>());
            Assert.DoesNotContain("duplicate-key", System.Text.Json.JsonSerializer.Serialize(finding), StringComparison.Ordinal);
        }

        /// <summary>Proves cardinality-violation examples are hashed keys, not raw business values.</summary>
        [Fact]
        public void CardinalityViolation_ExamplesAreProtectedKeyHashes()
        {
            List<SourceRecord> rows = new List<SourceRecord>
            {
                new SourceRecord("R1", new JsonObject { ["id"] = "SECRET-KEY" }),
                new SourceRecord("R2", new JsonObject { ["id"] = "SECRET-KEY" }),
                new SourceRecord("R3", new JsonObject { ["id"] = "SECRET-KEY" })
            };
            QualityGateRule rule = Rule(new QualityGateRuleSpec { Name = "id.cardinality", Phase = QualityGatePhase.PreLoad, Action = QualityGateAction.Block, Kind = QualityCheckKind.Cardinality, Field = "id", MinInt = 1, MaxInt = 2, MaxViolations = 0, MaxExamples = 1 });

            QualityGateReport report = QualityGateEvaluator.Evaluate(new QualityGateRule[] { rule }, rows, QualityGatePhase.PreLoad, "fp");

            QualityGateFinding finding = Assert.Single(report.Findings);
            JsonArray examples = finding.Evidence!["examples"]!.AsArray();
            JsonNode? example = Assert.Single(examples);
            string expected = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("SECRET-KEY")));
            Assert.Equal(expected, example!.GetValue<string>());
            Assert.DoesNotContain("SECRET-KEY", System.Text.Json.JsonSerializer.Serialize(finding), StringComparison.Ordinal);
        }

        /// <summary>Proves the same gate policy can be reused after a failed run and blocks until data is fixed.</summary>
        [Fact]
        public async Task SamePolicy_ResumedRunAfterFix_UsesSameRules()
        {
            QualityGateRule rule = Rule(new QualityGateRuleSpec { Name = "rows.zero", Phase = QualityGatePhase.PreLoad, Action = QualityGateAction.Block, Kind = QualityCheckKind.RowCount, MinInt = 1, MaxInt = 100, MaxViolations = 0 });
            MigrationEngine engine = new MigrationEngine(new InMemoryCheckpointStore());
            FakeTarget target = new FakeTarget();
            MigrationPlan plan = OrderPlan();
            MigrationRunOptions options = ApplyOptions("fp-fixed");

            RunSummary blocked = await MigrationQualityExtensions.RunWithQualityGatesAsync(engine, plan, new FakeSource(new List<SourceRecord>(), "fp-empty"), target, options, new QualityGateRule[] { rule }, CancellationToken.None);
            Assert.Equal(0, target.Writes);
            Assert.Equal("zero-row-source", blocked.Rows[0].ReasonCode);

            List<SourceRecord> fixedRows = new List<SourceRecord> { Order("O1", "C1", 10m, "USD", "2026-01-01T00:00:00Z", "A", 10m, 0m, 0m) };
            RunSummary applied = await MigrationQualityExtensions.RunWithQualityGatesAsync(engine, plan, new FakeSource(fixedRows, "fp-fixed"), target, options, new QualityGateRule[] { rule }, CancellationToken.None);

            Assert.Equal(1, applied.Written);
            Assert.Equal(1, target.Writes);
        }

        private static QualityGateRule Rule(QualityGateRuleSpec spec)
        {
            return new QualityGateRule(spec);
        }

        private static MigrationRunOptions ApplyOptions(string fingerprint)
        {
            return new MigrationRunOptions(false, true, fingerprint, OrderPlan().ComputePlanHash());
        }

        private static MigrationPlan OrderPlan()
        {
            return new MigrationPlan(new MigrationPlanSpec
            {
                PlanVersion = "1.0",
                Name = "orders",
                SourceSchemaName = "src",
                TargetSchemaName = "dst",
                SourceKeyField = "id",
                TargetKeyField = "id",
                ApplyMode = ApplyMode.Upsert,
                DuplicatePolicy = DuplicatePolicy.Error,
                BatchSize = 100,
                Mappings = new FieldMapping[] { FieldMapping.Create("id", "id").Required(), FieldMapping.Create("customerId", "customerId").Required(), FieldMapping.Create("amount", "amount").Required(), FieldMapping.Create("currency", "currency").Required() },
                TargetSchema = new FieldSchema[] { new FieldSchema("id", FieldType.String, true, null), new FieldSchema("customerId", FieldType.String, true, null), new FieldSchema("amount", FieldType.Decimal, true, 2), new FieldSchema("currency", FieldType.String, true, null) }
            });
        }

        private static MigrationPlan PostLoadTargetPlan()
        {
            return new MigrationPlan(new MigrationPlanSpec
            {
                PlanVersion = "1.0",
                Name = "orders-settled",
                SourceSchemaName = "src",
                TargetSchemaName = "dst",
                SourceKeyField = "id",
                TargetKeyField = "id",
                ApplyMode = ApplyMode.Upsert,
                DuplicatePolicy = DuplicatePolicy.Error,
                BatchSize = 100,
                Mappings = new FieldMapping[] { FieldMapping.Create("id", "id").Required(), FieldMapping.Create("customerId", "customerId").Required(), FieldMapping.Create("amount", "amount").Required(), FieldMapping.Create("currency", "settledCurrency").Required() },
                TargetSchema = new FieldSchema[] { new FieldSchema("id", FieldType.String, true, null), new FieldSchema("customerId", FieldType.String, true, null), new FieldSchema("amount", FieldType.Decimal, true, 2), new FieldSchema("settledCurrency", FieldType.String, true, null) }
            });
        }

        private static SourceRecord Customer(string id)
        {
            return new SourceRecord(id, JsonNode.Parse("{\"id\":\"" + id + "\",\"name\":\"Customer " + id + "\"}")!.AsObject());
        }

        private static SourceRecord Order(string id, string customerId, decimal? amount, string currency, string updatedAt, string status, decimal net = 0m, decimal tax = 0m, decimal fee = 0m, bool includeUnexpectedColumn = false)
        {
            JsonObject obj = new JsonObject();
            obj["id"] = id;
            obj["customerId"] = customerId;
            if (amount.HasValue) { obj["amount"] = amount.Value; } else { obj["amount"] = null; }
            obj["currency"] = currency;
            obj["updatedAt"] = updatedAt;
            obj["status"] = status;
            obj["netPlusTax"] = net + tax + fee;
            if (includeUnexpectedColumn) { obj["newColumn"] = "surprise"; }
            return new SourceRecord(id, obj);
        }

        private sealed class FakeSource : ISourceAdapter
        {
            private readonly string fingerprint;
            private readonly IReadOnlyList<SourceRecord> rows;

            public FakeSource(IReadOnlyList<SourceRecord> rows, string fingerprint)
            {
                this.fingerprint = fingerprint;
                this.rows = rows;
            }

            public ProviderCapabilities Capabilities { get { return new ProviderCapabilities(true, false, false, false, false); } }

            public string Name { get { return "fake"; } }
            public int Reads { get; private set; }

            public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
            {
                DataSchema schema = new DataSchema("src", new FieldSchema[] { new FieldSchema("id", FieldType.String, true, null), new FieldSchema("customerId", FieldType.String, true, null) });
                return Task.FromResult(schema);
            }

            public Task<string> GetFingerprintAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult(fingerprint);
            }

            public async IAsyncEnumerable<SourceRecord> ReadAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
            {
                Reads++;
                for (int i = 0; i < rows.Count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    yield return rows[i];
                    await Task.Yield();
                }
            }
        }

        private sealed class FakeTarget : ITargetAdapter
        {
            public int Writes { get; private set; }

            public ProviderCapabilities Capabilities { get { return new ProviderCapabilities(false, true, true, true, false); } }

            public string Name { get { return "fake-target"; } }

            public Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken)
            {
                DataSchema schema = new DataSchema("dst", new FieldSchema[] { new FieldSchema("id", FieldType.String, true, null), new FieldSchema("currency", FieldType.String, true, null) });
                return Task.FromResult(schema);
            }

            public Task<JsonObject?> FindByKeyAsync(string targetKey, CancellationToken cancellationToken)
            {
                return Task.FromResult<JsonObject?>(null);
            }

            public Task<WriteReceipt> WriteAsync(string targetKey, JsonObject row, ApplyMode mode, CancellationToken cancellationToken)
            {
                Writes++;
                return Task.FromResult(new WriteReceipt(WriteStatus.Applied, "ok"));
            }
        }
    }
}
