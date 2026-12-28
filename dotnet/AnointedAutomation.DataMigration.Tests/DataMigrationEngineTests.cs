// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.DataMigration;
using AnointedAutomation.Matching;
using Xunit;

namespace AnointedAutomation.DataMigration.Tests
{
    /// <summary>
    /// Proves the engine matches exact identifiers, scores fuzzy candidates within bounded blocks, flags
    /// ambiguous ties, chooses survivors by policy, leaves the source unchanged and repeats the same result.
    /// </summary>
    public sealed class DataMigrationEngineTests
    {
        /// <summary>
        /// Applying an Accept decision to a manual group chooses the named survivor, records the decision and
        /// removes the group from the review queue, while leaving the original report unchanged.
        /// </summary>
        [Fact]
        public void ApplyDecisions_AcceptOnManualGroup_AppliesSurvivorAndRecordsDecision()
        {
            (MatchingReport report, MatchGroup manualGroup) = ExactManualPairReport();
            EntityDecision decision = new EntityDecision(
                recordId: "b",
                groupId: manualGroup.GroupId,
                decision: ReviewDecision.Accept,
                reasonCode: "reviewed-accept",
                survivorId: "b",
                evidenceFieldNames: new[] { "id" },
                decidedAt: new DateTimeOffset(2026, 12, 28, 10, 0, 0, TimeSpan.Zero));

            MatchingReport updated = DataMigrationEngine.ApplyDecisions(report, new EntityDecision[] { decision });

            MatchGroup group = Assert.Single(updated.Groups);
            Assert.Equal(MatchGroupKind.Exact, group.Kind);
            Assert.Equal("b", group.SurvivorId);
            Assert.False(group.NeedsReview);
            Assert.Equal(0, updated.ReviewQueueCount);
            EntityDecision recorded = Assert.Single(group.Decisions);
            Assert.Equal(ReviewDecision.Accept, recorded.Decision);
            Assert.Equal(manualGroup.GroupId, recorded.GroupId);
            Assert.Equal(1, report.ReviewQueueCount);
            Assert.Equal(MatchGroupKind.Manual, report.Groups[0].Kind);
        }

        /// <summary>
        /// Deferring an accepted fuzzy group keeps its result but puts it back in the review queue for a later cycle.
        /// </summary>
        [Fact]
        public void ApplyDecisions_DeferKeepsInReviewQueue()
        {
            (MatchingReport report, MatchGroup fuzzyGroup) = FuzzyPairReport(SurvivorPolicy.KeepFirst);
            EntityDecision decision = new EntityDecision(
                recordId: "a",
                groupId: fuzzyGroup.GroupId,
                decision: ReviewDecision.Defer,
                reasonCode: "deferred-waiting-context",
                survivorId: null,
                evidenceFieldNames: Array.Empty<string>(),
                decidedAt: new DateTimeOffset(2026, 12, 28, 10, 0, 0, TimeSpan.Zero));

            MatchingReport updated = DataMigrationEngine.ApplyDecisions(report, new EntityDecision[] { decision });

            MatchGroup group = Assert.Single(updated.Groups);
            Assert.Equal(MatchGroupKind.Fuzzy, group.Kind);
            Assert.True(group.NeedsReview);
            Assert.Equal(1, updated.ReviewQueueCount);
            Assert.Equal(fuzzyGroup.GroupId, Assert.Single(updated.ReviewQueue).GroupId);
            Assert.Single(group.Decisions);
            Assert.Equal(0, report.ReviewQueueCount);
        }

        /// <summary>
        /// A decision that names a group not in the report is rejected with a clear error.
        /// </summary>
        [Fact]
        public void ApplyDecisions_InvalidGroup_Throws()
        {
            MatchingReport report = ExactManualPairReport().Report;
            EntityDecision decision = new EntityDecision(
                recordId: "a",
                groupId: "missing-group",
                decision: ReviewDecision.Reject,
                reasonCode: "not-duplicate",
                survivorId: null,
                evidenceFieldNames: Array.Empty<string>(),
                decidedAt: new DateTimeOffset(2026, 12, 28, 10, 0, 0, TimeSpan.Zero));

            Assert.Throws<ArgumentException>(() => DataMigrationEngine.ApplyDecisions(report, new EntityDecision[] { decision }));
        }

        /// <summary>
        /// An Accept decision whose survivor is not a member of the target group is rejected.
        /// </summary>
        [Fact]
        public void ApplyDecisions_InvalidSurvivor_Throws()
        {
            (MatchingReport report, MatchGroup manualGroup) = ExactManualPairReport();
            EntityDecision decision = new EntityDecision(
                recordId: "a",
                groupId: manualGroup.GroupId,
                decision: ReviewDecision.Accept,
                reasonCode: "reviewed-accept",
                survivorId: "not-a-member",
                evidenceFieldNames: Array.Empty<string>(),
                decidedAt: new DateTimeOffset(2026, 12, 28, 10, 0, 0, TimeSpan.Zero));

            Assert.Throws<ArgumentException>(() => DataMigrationEngine.ApplyDecisions(report, new EntityDecision[] { decision }));
        }

        /// <summary>
        /// Rejecting a fuzzy group preserves its best score and contributions as false-positive evidence and clears
        /// its survivor.
        /// </summary>
        [Fact]
        public void ApplyDecisions_RejectPreservesEvidence()
        {
            (MatchingReport report, MatchGroup fuzzyGroup) = FuzzyPairReport(SurvivorPolicy.KeepFirst);
            EntityDecision decision = new EntityDecision(
                recordId: "a",
                groupId: fuzzyGroup.GroupId,
                decision: ReviewDecision.Reject,
                reasonCode: "reviewer-false-positive",
                survivorId: null,
                evidenceFieldNames: new[] { "name", "email" },
                decidedAt: new DateTimeOffset(2026, 12, 28, 10, 0, 0, TimeSpan.Zero));

            MatchingReport updated = DataMigrationEngine.ApplyDecisions(report, new EntityDecision[] { decision });

            MatchGroup group = Assert.Single(updated.Groups);
            Assert.Equal(MatchGroupKind.Rejected, group.Kind);
            Assert.Null(group.SurvivorId);
            Assert.False(group.NeedsReview);
            Assert.Equal(fuzzyGroup.BestScore, group.BestScore);
            Assert.Equal(fuzzyGroup.TopContributions.Count, group.TopContributions.Count);
            Assert.Single(group.Decisions);
            Assert.Equal(MatchGroupKind.Fuzzy, fuzzyGroup.Kind);
        }

        /// <summary>
        /// Configuration validation rejects a non-positive comparison bound instead of silently ignoring it.
        /// </summary>
        [Fact]
        public void Ctor_MaxComparisonsOutOfRange_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MatchingConfiguration(
                exactIdFields: Array.Empty<string>(),
                blockingFields: new[] { "email" },
                fuzzyFields: new MatchField<MigrationRecord>[]
                {
                    new MatchField<MigrationRecord>("name", 1.0, record => RecordField(record, "name")),
                },
                scoreBounds: new MatchingConfiguration.ScoreBounds(0.75, 0.1),
                ignoreCase: true,
                maxCandidatesPerBlock: 25,
                maxComparisonsPerBlock: 0,
                survivorPolicy: SurvivorPolicy.KeepFirst));
        }

        /// <summary>
        /// Configuration validation rejects a threshold outside [0, 1] instead of scoring against a bad value.
        /// </summary>
        [Fact]
        public void Ctor_ThresholdOutOfRange_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MatchingConfiguration(
                exactIdFields: Array.Empty<string>(),
                blockingFields: new[] { "email" },
                fuzzyFields: new MatchField<MigrationRecord>[]
                {
                    new MatchField<MigrationRecord>("name", 1.0, record => RecordField(record, "name")),
                },
                scoreBounds: new MatchingConfiguration.ScoreBounds(1.5, 0.1),
                ignoreCase: true,
                maxCandidatesPerBlock: 25,
                survivorPolicy: SurvivorPolicy.KeepFirst));
        }

        /// <summary>
        /// Configuration validation rejects an unknown survivor policy instead of falling back silently.
        /// </summary>
        [Fact]
        public void Ctor_UnknownSurvivorPolicy_Throws()
        {
            Assert.Throws<ArgumentException>(() => new MatchingConfiguration(
                exactIdFields: Array.Empty<string>(),
                blockingFields: new[] { "email" },
                fuzzyFields: new MatchField<MigrationRecord>[]
                {
                    new MatchField<MigrationRecord>("name", 1.0, record => RecordField(record, "name")),
                },
                scoreBounds: new MatchingConfiguration.ScoreBounds(0.75, 0.1),
                ignoreCase: true,
                maxCandidatesPerBlock: 25,
                survivorPolicy: SurvivorPolicy.Unknown));
        }

        /// <summary>
        /// The typed decision contract records a reviewer decision with field names only, never personal values.
        /// </summary>
        [Fact]
        public void EntityDecision_ContractRecordsFieldNamesOnly()
        {
            DateTimeOffset decidedAt = new DateTimeOffset(2026, 12, 28, 10, 0, 0, TimeSpan.Zero);
            EntityDecision decision = new EntityDecision(
                recordId: "a",
                groupId: "fuzzy:a",
                decision: ReviewDecision.Accept,
                reasonCode: "accepted-by-reviewer",
                survivorId: "a",
                evidenceFieldNames: new[] { "name", "email" },
                decidedAt: decidedAt);

            Assert.Equal("a", decision.RecordId);
            Assert.Equal("fuzzy:a", decision.GroupId);
            Assert.Equal(ReviewDecision.Accept, decision.Decision);
            Assert.Equal("accepted-by-reviewer", decision.ReasonCode);
            Assert.Equal("a", decision.SurvivorId);
            Assert.Equal(new[] { "name", "email" }, decision.EvidenceFieldNames);
            Assert.Equal(decidedAt, decision.DecidedAt);
        }

        /// <summary>
        /// The typed decision contract rejects an unknown decision instead of recording a default.
        /// </summary>
        [Fact]
        public void EntityDecision_UnknownDecision_Throws()
        {
            Assert.Throws<ArgumentException>(() => new EntityDecision(
                recordId: "a",
                groupId: "g",
                decision: ReviewDecision.Unknown,
                reasonCode: "code",
                survivorId: null,
                evidenceFieldNames: Array.Empty<string>(),
                decidedAt: DateTimeOffset.UtcNow));
        }

        /// <summary>
        /// Blocking keys are normalized with trim, case folding and NFC, so records differing only by surrounding
        /// whitespace or case still land in the same block and can be scored.
        /// </summary>
        [Fact]
        public void Run_BlockingKeysTrimAndIgnoreCase_FuzzyGroupAccepted()
        {
            MatchingConfiguration configuration = Configuration(survivorPolicy: SurvivorPolicy.KeepFirst);
            MigrationRecord first = Record("a", ("id", "1"), ("name", "Jane Smith"), ("email", "  Jane@Example.COM  "));
            MigrationRecord second = Record("b", ("id", "2"), ("name", "Jane Smith"), ("email", "jane@example.com"));

            MatchingReport report = DataMigrationEngine.Run(new MigrationRecord[] { first, second }, configuration);

            Assert.Equal(1, report.FuzzyGroupCount);
            MatchGroup group = Assert.Single(report.Groups);
            Assert.Equal(MatchGroupKind.Fuzzy, group.Kind);
            Assert.Equal(2, group.Members.Count);
        }

        /// <summary>
        /// One accepted pair in a shared-email block does not merge unrelated members or members with a missing
        /// exact id; the non-matching member stays unmatched instead of entering the fuzzy group.
        /// </summary>
        [Fact]
        public void Run_BlockWithAcceptedPairAndUnrelatedMember_OnlyMatchingPairGrouped()
        {
            MatchingConfiguration configuration = Configuration(survivorPolicy: SurvivorPolicy.KeepFirst);
            MigrationRecord first = Record("a", ("id", "E1"), ("name", "Jane Smith"), ("email", "shared@example.com"));
            MigrationRecord second = Record("b", ("name", "Jane Smyth"), ("email", "shared@example.com"));
            MigrationRecord unrelated = Record("c", ("id", "E2"), ("name", "Zachary Zulu"), ("email", "shared@example.com"));

            MatchingReport report = DataMigrationEngine.Run(new MigrationRecord[] { first, second, unrelated }, configuration);

            Assert.Equal(0, report.ExactGroupCount);
            Assert.Equal(1, report.FuzzyGroupCount);
            Assert.Equal(1, report.UnmatchedCount);
            Assert.Equal(2, report.Groups.Count);
            MatchGroup group = report.Groups[0];
            Assert.Equal(MatchGroupKind.Fuzzy, group.Kind);
            Assert.Equal(2, group.Members.Count);
            Assert.Equal("a", group.Members[0].SourceId);
            Assert.Equal("b", group.Members[1].SourceId);
            Assert.Equal("a", group.SurvivorId);
            MatchGroup unmatched = report.Groups[1];
            Assert.Equal(MatchGroupKind.Unmatched, unmatched.Kind);
            Assert.Equal("c", unmatched.Members[0].SourceId);
        }

        /// <summary>
        /// Reaching the configured per-block comparison bound marks the whole block incomplete, keeps every member
        /// for review and reports the performed comparison count instead of returning a partial silent result.
        /// </summary>
        [Fact]
        public void Run_ComparisonLimitReached_IncompleteGroupInReviewQueue()
        {
            MatchingConfiguration configuration = new MatchingConfiguration(
                exactIdFields: new[] { "id" },
                blockingFields: new[] { "email" },
                fuzzyFields: new MatchField<MigrationRecord>[]
                {
                    new MatchField<MigrationRecord>("name", 2.0, record => RecordField(record, "name")),
                    new MatchField<MigrationRecord>("email", 1.0, record => RecordField(record, "email")),
                },
                scoreBounds: new MatchingConfiguration.ScoreBounds(0.75, 0.1),
                ignoreCase: true,
                maxCandidatesPerBlock: 25,
                maxComparisonsPerBlock: 1,
                survivorPolicy: SurvivorPolicy.KeepFirst);
            MigrationRecord[] records = SharedEmailTriple();

            MatchingReport report = DataMigrationEngine.Run(records, configuration);

            Assert.Equal(1, report.IncompleteGroupCount);
            Assert.Equal(0, report.TruncatedBlockCount);
            Assert.Equal(1, report.TotalComparisons);
            Assert.Equal(0, report.UnmatchedCount);
            Assert.Equal(1, report.ReviewQueueCount);
            MatchGroup group = Assert.Single(report.ReviewQueue);
            Assert.Equal(MatchGroupKind.Incomplete, group.Kind);
            Assert.True(group.IsIncomplete);
            Assert.Null(group.SurvivorId);
            Assert.True(group.NeedsReview);
            Assert.Equal(3, group.Members.Count);
            Assert.Equal(1, group.Comparisons);
        }

        /// <summary>
        /// Two records with contradictory names on a shared blocking key are rejected as a group whose best
        /// below-threshold score and field contributions are still retained as false-positive evidence.
        /// </summary>
        [Fact]
        public void Run_ContradictoryFieldsBelowThreshold_RejectedGroup()
        {
            MatchingConfiguration configuration = Configuration(survivorPolicy: SurvivorPolicy.KeepFirst);
            MigrationRecord first = Record("a", ("id", "1"), ("name", "Alice Anderson"), ("email", "shared@example.com"));
            MigrationRecord second = Record("b", ("id", "2"), ("name", "Zachary Zulu"), ("email", "shared@example.com"));

            MatchingReport report = DataMigrationEngine.Run(new MigrationRecord[] { first, second }, configuration);

            Assert.Equal(1, report.RejectedGroupCount);
            MatchGroup group = Assert.Single(report.Groups);
            Assert.Equal(MatchGroupKind.Rejected, group.Kind);
            Assert.False(group.NeedsReview);
            Assert.True(group.BestScore.HasValue);
            Assert.True(group.BestScore.Value < configuration.Threshold);
            Assert.NotEmpty(group.TopContributions);
            Assert.All(group.TopContributions, contribution => Assert.False(string.IsNullOrWhiteSpace(contribution.FieldName)));
        }

        /// <summary>
        /// Two records sharing every exact id field after trim, case folding and NFC form one exact group whose
        /// survivor is the first record. Normalized equal exact ids are the configured proof of duplication.
        /// </summary>
        [Fact]
        public void Run_ExactKeysTrimCaseAndUnicode_ExactGroupAccepted()
        {
            MatchingConfiguration configuration = Configuration(survivorPolicy: SurvivorPolicy.KeepFirst);
            string composed = "  Caf\u00E9  ";
            string decomposedUpper = "CAFE\u0301";
            MigrationRecord first = Record("a", ("id", composed), ("name", "Jane Smith"), ("email", "first@example.com"));
            MigrationRecord second = Record("b", ("id", decomposedUpper), ("name", "Jane Smith"), ("email", "second@example.com"));

            MatchingReport report = DataMigrationEngine.Run(new MigrationRecord[] { first, second }, configuration);

            Assert.Equal(1, report.ExactGroupCount);
            MatchGroup group = Assert.Single(report.Groups);
            Assert.Equal(MatchGroupKind.Exact, group.Kind);
            Assert.Equal(2, group.Members.Count);
            Assert.Equal("a", group.SurvivorId);
        }

        /// <summary>
        /// A blocking block larger than MaxCandidatesPerBlock is routed to review with every member retained and
        /// the truncation count reported, so no record is dropped or turned into an unmatched leftover.
        /// </summary>
        [Fact]
        public void Run_MaxCandidatesExceeded_IncompleteGroupInReviewQueue()
        {
            MatchingConfiguration configuration = new MatchingConfiguration(
                exactIdFields: new[] { "id" },
                blockingFields: new[] { "email" },
                fuzzyFields: new MatchField<MigrationRecord>[]
                {
                    new MatchField<MigrationRecord>("name", 2.0, record => RecordField(record, "name")),
                    new MatchField<MigrationRecord>("email", 1.0, record => RecordField(record, "email")),
                },
                scoreBounds: new MatchingConfiguration.ScoreBounds(0.75, 0.1),
                ignoreCase: true,
                maxCandidatesPerBlock: 2,
                survivorPolicy: SurvivorPolicy.KeepFirst);
            MigrationRecord[] records = SharedEmailTriple();

            MatchingReport report = DataMigrationEngine.Run(records, configuration);

            Assert.Equal(1, report.IncompleteGroupCount);
            Assert.Equal(1, report.TruncatedBlockCount);
            Assert.Equal(0, report.TotalComparisons);
            Assert.Equal(0, report.UnmatchedCount);
            Assert.Equal(0, report.FuzzyGroupCount);
            Assert.Equal(1, report.ReviewQueueCount);
            MatchGroup group = Assert.Single(report.ReviewQueue);
            Assert.Equal(MatchGroupKind.Incomplete, group.Kind);
            Assert.True(group.IsIncomplete);
            Assert.Null(group.SurvivorId);
            Assert.True(group.NeedsReview);
            Assert.Equal(3, group.Members.Count);
            Assert.Equal(0, group.Comparisons);
        }

        /// <summary>
        /// Misspelled names still score above the threshold because rune-aware Levenshtein similarity tolerates
        /// small edit distance after NFC normalization.
        /// </summary>
        [Fact]
        public void Run_MisspelledName_FuzzyGroupAccepted()
        {
            MatchingConfiguration configuration = Configuration(survivorPolicy: SurvivorPolicy.KeepFirst);
            MigrationRecord first = Record("a", ("id", "1"), ("name", "Jane Smith"), ("email", "jane@example.com"));
            MigrationRecord second = Record("b", ("id", "2"), ("name", "Jayn Smyth"), ("email", "jane@example.com"));

            MatchingReport report = DataMigrationEngine.Run(new MigrationRecord[] { first, second }, configuration);

            Assert.Equal(1, report.FuzzyGroupCount);
            MatchGroup group = Assert.Single(report.Groups);
            Assert.Equal(MatchGroupKind.Fuzzy, group.Kind);
            Assert.True(group.BestScore.HasValue);
            Assert.True(group.BestScore.Value >= configuration.Threshold);
        }

        /// <summary>
        /// Run rejects a null configuration with a clear error.
        /// </summary>
        [Fact]
        public void Run_NullConfiguration_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => DataMigrationEngine.Run(new MigrationRecord[] { Record("a", ("id", "1")) }, null!));
        }

        /// <summary>
        /// Run rejects a null record list with a clear error.
        /// </summary>
        [Fact]
        public void Run_NullRecords_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => DataMigrationEngine.Run(null!, Configuration(survivorPolicy: SurvivorPolicy.KeepFirst)));
        }

        /// <summary>
        /// A record missing every exact id field is not an exact duplicate, because missing identifiers are never
        /// treated as proof of duplication.
        /// </summary>
        [Fact]
        public void Run_RecordMissingExactId_NotAnExactGroup()
        {
            MatchingConfiguration configuration = Configuration(survivorPolicy: SurvivorPolicy.KeepFirst);
            MigrationRecord withId = Record("a", ("id", "E1"), ("name", "Jane Smith"), ("email", "jane@example.com"));
            MigrationRecord withoutId = Record("b", ("name", "Jane Smith"), ("email", "jane@example.com"));

            MatchingReport report = DataMigrationEngine.Run(new MigrationRecord[] { withId, withoutId }, configuration);

            Assert.Equal(0, report.ExactGroupCount);
            Assert.Equal(1, report.FuzzyGroupCount);
            Assert.Equal(0, report.UnmatchedCount);
            MatchGroup group = Assert.Single(report.Groups);
            Assert.Equal(MatchGroupKind.Fuzzy, group.Kind);
            Assert.Equal(2, group.Members.Count);
        }

        /// <summary>
        /// Two records sharing an exact id under the Manual policy form a manual group with no survivor and a
        /// review queue entry, so nothing is merged without a reviewer decision.
        /// </summary>
        [Fact]
        public void Run_SameExactIdWithManualPolicy_ManualGroupInReviewQueue()
        {
            MatchingReport report = ExactManualPairReport().Report;

            Assert.Equal(1, report.ManualGroupCount);
            Assert.Equal(1, report.ReviewQueueCount);
            MatchGroup group = Assert.Single(report.ReviewQueue);
            Assert.Equal(MatchGroupKind.Manual, group.Kind);
            Assert.Null(group.SurvivorId);
            Assert.True(group.NeedsReview);
        }

        /// <summary>
        /// The engine result is repeatable: two runs over the same input produce identical group counts,
        /// survivors, scores and comparison totals.
        /// </summary>
        [Fact]
        public void Run_SameInputTwice_IdenticalResults()
        {
            MatchingConfiguration configuration = Configuration(survivorPolicy: SurvivorPolicy.KeepFirst);
            MigrationRecord[] records = new MigrationRecord[]
            {
                Record("a", ("id", "1"), ("name", "Jane Smith"), ("email", "jane@example.com")),
                Record("b", ("id", "2"), ("name", "Jane Smith"), ("email", "jane@example.com")),
                Record("c", ("id", "3"), ("name", "Bob Jones"), ("email", "bob@example.com")),
            };

            MatchingReport first = DataMigrationEngine.Run(records, configuration);
            MatchingReport second = DataMigrationEngine.Run(records, configuration);

            Assert.Equal(first.TotalComparisons, second.TotalComparisons);
            Assert.Equal(first.ExactGroupCount, second.ExactGroupCount);
            Assert.Equal(first.FuzzyGroupCount, second.FuzzyGroupCount);
            Assert.Equal(first.ReviewQueueCount, second.ReviewQueueCount);
            for (int index = 0; index < first.Groups.Count; index++)
            {
                Assert.Equal(first.Groups[index].GroupId, second.Groups[index].GroupId);
                Assert.Equal(first.Groups[index].Kind, second.Groups[index].Kind);
                Assert.Equal(first.Groups[index].SurvivorId, second.Groups[index].SurvivorId);
                Assert.True(first.Groups[index].BestScore.HasValue == second.Groups[index].BestScore.HasValue);
                if (first.Groups[index].BestScore.HasValue)
                {
                    Assert.Equal(first.Groups[index].BestScore!.Value, second.Groups[index].BestScore!.Value, 5);
                }
            }
        }

        /// <summary>
        /// Source records are never mutated: field values read before the run are identical after the run.
        /// </summary>
        [Fact]
        public void Run_SourceRecordsNeverMutated()
        {
            MatchingConfiguration configuration = Configuration(survivorPolicy: SurvivorPolicy.KeepFirst);
            MigrationRecord record = Record("a", ("id", "1"), ("name", "Jane Smith"), ("email", "jane@example.com"));

            Dictionary<string, string?> before = new Dictionary<string, string?>(record.Fields, StringComparer.Ordinal);
            string beforeId = record.SourceId;

            DataMigrationEngine.Run(new MigrationRecord[] { record }, configuration);

            Assert.Equal(beforeId, record.SourceId);
            Assert.Equal(before.Count, record.Fields.Count);
            foreach (KeyValuePair<string, string?> entry in before)
            {
                Assert.True(record.Fields.TryGetValue(entry.Key, out string? after));
                Assert.Equal(entry.Value, after);
            }
        }

        /// <summary>
        /// KeepHighestScore chooses the record involved in the best scoring pair as the survivor.
        /// </summary>
        [Fact]
        public void Run_SurvivorKeepHighestScore_ChoosesBestScoredRecord()
        {
            (MatchingReport report, MatchGroup group) = FuzzyPairReport(SurvivorPolicy.KeepHighestScore);

            Assert.Equal(MatchGroupKind.Fuzzy, group.Kind);
            Assert.Equal("a", group.SurvivorId);
            Assert.False(group.NeedsReview);
            Assert.Single(report.Groups);
        }

        /// <summary>
        /// KeepLast chooses the last record in stable order as the survivor of a fuzzy group.
        /// </summary>
        [Fact]
        public void Run_SurvivorKeepLast_ChoosesLastRecord()
        {
            MatchGroup group = FuzzyPairReport(SurvivorPolicy.KeepLast).Group;

            Assert.Equal("b", group.SurvivorId);
        }

        /// <summary>
        /// Thirty thousand mostly unique records produce far fewer than all-pairs comparisons, because blocking
        /// restricts comparisons to records that share a normalized composite key.
        /// </summary>
        [Fact]
        public void Run_ThirtyThousandRecords_ComparisonsBoundedByBlocking()
        {
            MatchingConfiguration configuration = Configuration(survivorPolicy: SurvivorPolicy.KeepFirst);
            List<MigrationRecord> records = new List<MigrationRecord>(30000);
            for (int index = 0; index < 30000; index++)
            {
                records.Add(Record("r" + index, ("id", "id-" + index), ("name", "Person " + index), ("email", "person" + index + "@example.com")));
            }

            // A small cluster shares a blocking key and similar names; everything else is unique.
            records.Add(Record("x1", ("id", "x1"), ("name", "Jane Smith"), ("email", "cluster@example.com")));
            records.Add(Record("x2", ("id", "x2"), ("name", "Jane Smyth"), ("email", "cluster@example.com")));

            MatchingReport report = DataMigrationEngine.Run(records, configuration);

            Assert.True(report.TotalComparisons < 10000, "Comparisons were " + report.TotalComparisons + ", not bounded by blocking.");
            Assert.True(report.SourceUnchanged);
            Assert.True(report.TotalComparisons < ((long)records.Count * records.Count) / 2, "Comparisons must stay below all-pairs.");

            MatchingReport secondReport = DataMigrationEngine.Run(records, configuration);
            Assert.Equal(report.TotalComparisons, secondReport.TotalComparisons);
            Assert.Equal(report.Groups.Count, secondReport.Groups.Count);
            Assert.Equal(report.ExactGroupCount, secondReport.ExactGroupCount);
            Assert.Equal(report.FuzzyGroupCount, secondReport.FuzzyGroupCount);
            Assert.Equal(report.RejectedGroupCount, secondReport.RejectedGroupCount);
            Assert.Equal(report.ReviewQueueCount, secondReport.ReviewQueueCount);
            Assert.Equal(report.UnmatchedCount, secondReport.UnmatchedCount);
            List<string> firstSignatures = new List<string>(report.Groups.Count);
            List<string> secondSignatures = new List<string>(secondReport.Groups.Count);
            for (int index = 0; index < report.Groups.Count; index++)
            {
                firstSignatures.Add(GroupSignature(report.Groups[index]));
                secondSignatures.Add(GroupSignature(secondReport.Groups[index]));
            }

            Assert.Equal(firstSignatures, secondSignatures);
        }

        /// <summary>
        /// Two top candidates whose scores are within the ambiguity margin form an ambiguous group with no
        /// survivor, placed in the review queue.
        /// </summary>
        [Fact]
        public void Run_TopTwoScoresWithinAmbiguityMargin_AmbiguousGroupInReviewQueue()
        {
            double threshold = 0.75;
            double margin = 0.2;
            MatchingConfiguration configuration = new MatchingConfiguration(
                exactIdFields: Array.Empty<string>(),
                blockingFields: new[] { "email" },
                fuzzyFields: new MatchField<MigrationRecord>[]
                {
                    new MatchField<MigrationRecord>("name", 1.0, record => RecordField(record, "name")),
                },
                scoreBounds: new MatchingConfiguration.ScoreBounds(threshold, margin),
                ignoreCase: true,
                maxCandidatesPerBlock: 25,
                survivorPolicy: SurvivorPolicy.KeepFirst);
            MigrationRecord[] records = SharedEmailTriple();

            MatchingReport report = DataMigrationEngine.Run(records, configuration);

            Assert.Equal(1, report.AmbiguousGroupCount);
            Assert.Equal(1, report.ReviewQueueCount);
            MatchGroup group = Assert.Single(report.ReviewQueue);
            Assert.Equal(MatchGroupKind.Ambiguous, group.Kind);
            Assert.Null(group.SurvivorId);
            Assert.True(group.NeedsReview);
            Assert.Equal(3, group.Members.Count);
        }

        /// <summary>
        /// Two records sharing the blocking key and near-identical names form one fuzzy group above the
        /// threshold, with the first record as survivor.
        /// </summary>
        [Fact]
        public void Run_TwinsSharingEmailAndName_FuzzyGroupAccepted()
        {
            (MatchingReport report, MatchGroup group) = FuzzyPairReport(SurvivorPolicy.KeepFirst);

            Assert.Equal(1, report.FuzzyGroupCount);
            Assert.Equal(MatchGroupKind.Fuzzy, group.Kind);
            Assert.True(group.BestScore.HasValue);
            Assert.True(group.BestScore.Value >= 0.75);
            Assert.Equal("a", group.SurvivorId);
            Assert.False(group.NeedsReview);
        }

        /// <summary>
        /// Two records sharing every exact id field form one exact group whose survivor is the first record.
        /// Equal exact ids are the configured proof of duplication.
        /// </summary>
        [Fact]
        public void Run_TwoRecordsWithSameExactId_ExactGroupAcceptedKeepFirst()
        {
            MatchingConfiguration configuration = Configuration(survivorPolicy: SurvivorPolicy.KeepFirst);
            MigrationRecord first = Record("a", ("id", "E1"), ("name", "Jane Smith"), ("email", "jane@example.com"));
            MigrationRecord second = Record("b", ("id", "E1"), ("name", "Jane Smyth"), ("email", "jane@example.com"));

            MatchingReport report = DataMigrationEngine.Run(new MigrationRecord[] { first, second }, configuration);

            Assert.Equal(1, report.ExactGroupCount);
            Assert.Single(report.Groups);
            MatchGroup group = Assert.Single(report.Groups);
            Assert.Equal(MatchGroupKind.Exact, group.Kind);
            Assert.Equal(2, group.Members.Count);
            Assert.Equal("a", group.SurvivorId);
            Assert.False(group.NeedsReview);
        }

        /// <summary>
        /// Unicode strings that are canonically equivalent after NFC normalization score as identical.
        /// </summary>
        [Fact]
        public void Run_UnicodeNFCEquivalent_FuzzyGroupAccepted()
        {
            MatchingConfiguration configuration = Configuration(survivorPolicy: SurvivorPolicy.KeepFirst);
            string composed = "\u00E9"; // é as a single rune
            string decomposed = "e\u0301"; // e + combining acute accent
            MigrationRecord first = Record("a", ("id", "1"), ("name", composed), ("email", "jane@example.com"));
            MigrationRecord second = Record("b", ("id", "2"), ("name", decomposed), ("email", "jane@example.com"));

            MatchingReport report = DataMigrationEngine.Run(new MigrationRecord[] { first, second }, configuration);

            Assert.Equal(1, report.FuzzyGroupCount);
            MatchGroup group = Assert.Single(report.Groups);
            Assert.True(group.BestScore.HasValue);
            Assert.Equal(1.0, group.BestScore.Value, 5);
        }

        private static MatchingConfiguration Configuration(SurvivorPolicy survivorPolicy)
        {
            return new MatchingConfiguration(
                exactIdFields: new[] { "id" },
                blockingFields: new[] { "email" },
                fuzzyFields: new MatchField<MigrationRecord>[]
                {
                    new MatchField<MigrationRecord>("name", 2.0, record => RecordField(record, "name")),
                    new MatchField<MigrationRecord>("email", 1.0, record => RecordField(record, "email")),
                },
                scoreBounds: new MatchingConfiguration.ScoreBounds(0.75, 0.1),
                ignoreCase: true,
                maxCandidatesPerBlock: 25,
                survivorPolicy: survivorPolicy);
        }

        private static (MatchingReport Report, MatchGroup Group) ExactManualPairReport()
        {
            MatchingConfiguration configuration = Configuration(SurvivorPolicy.Manual);
            MigrationRecord first = Record("a", ("id", "E1"), ("name", "Jane Smith"));
            MigrationRecord second = Record("b", ("id", "E1"), ("name", "Jane Smyth"));
            MatchingReport report = DataMigrationEngine.Run(new MigrationRecord[] { first, second }, configuration);
            return (report, Assert.Single(report.Groups));
        }

        private static (MatchingReport Report, MatchGroup Group) FuzzyPairReport(SurvivorPolicy survivorPolicy)
        {
            MatchingConfiguration configuration = Configuration(survivorPolicy);
            MigrationRecord first = Record("a", ("id", "1"), ("name", "Jane Smith"), ("email", "jane@example.com"));
            MigrationRecord second = Record("b", ("id", "2"), ("name", "Jane Smith"), ("email", "jane@example.com"));
            MatchingReport report = DataMigrationEngine.Run(new MigrationRecord[] { first, second }, configuration);
            return (report, Assert.Single(report.Groups));
        }

        private static string GroupSignature(MatchGroup group)
        {
            string score = group.BestScore.HasValue
                ? group.BestScore.Value.ToString("R", CultureInfo.InvariantCulture)
                : "none";
            return group.GroupId + "|" + group.Kind + "|" + group.SurvivorId + "|" + score + "|" + group.Members.Count;
        }

        private static MigrationRecord Record(string sourceId, params (string name, string? value)[] fields)
        {
            Dictionary<string, string?> fieldValues = new Dictionary<string, string?>(fields.Length, StringComparer.Ordinal);
            foreach ((string name, string? value) in fields)
            {
                fieldValues[name] = value;
            }

            return new MigrationRecord(sourceId, fieldValues);
        }

        private static string? RecordField(MigrationRecord record, string name)
        {
            return record.Fields.TryGetValue(name, out string? value) ? value : null;
        }

        private static MigrationRecord[] SharedEmailTriple()
        {
            return new MigrationRecord[]
            {
                Record("a", ("id", "1"), ("name", "Jane Smith"), ("email", "shared@example.com")),
                Record("b", ("id", "2"), ("name", "Jane Smith"), ("email", "shared@example.com")),
                Record("c", ("id", "3"), ("name", "Jane Smith"), ("email", "shared@example.com")),
            };
        }
    }
}
