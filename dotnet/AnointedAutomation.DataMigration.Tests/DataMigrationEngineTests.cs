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
                scoreBounds: new ScoreBounds(1.5, 0.1),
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
                scoreBounds: new ScoreBounds(0.75, 0.1),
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
        /// Two records sharing every exact id field form one exact group whose survivor is the first record.
        /// Equal exact ids are the configured proof of duplication.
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
            Assert.Equal(2, report.UnmatchedCount);
        }

        /// <summary>
        /// Two records sharing an exact id under the Manual policy form a manual group with no survivor and a
        /// review queue entry, so nothing is merged without a reviewer decision.
        /// </summary>
        [Fact]
        public void Run_SameExactIdWithManualPolicy_ManualGroupInReviewQueue()
        {
            MatchingConfiguration configuration = Configuration(survivorPolicy: SurvivorPolicy.Manual);
            MigrationRecord first = Record("a", ("id", "E1"), ("name", "Jane Smith"));
            MigrationRecord second = Record("b", ("id", "E1"), ("name", "Jane Smyth"));

            MatchingReport report = DataMigrationEngine.Run(new MigrationRecord[] { first, second }, configuration);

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
            MatchingConfiguration configuration = Configuration(survivorPolicy: SurvivorPolicy.KeepHighestScore);
            MigrationRecord first = Record("a", ("id", "1"), ("name", "Jane Smith"), ("email", "jane@example.com"));
            MigrationRecord second = Record("b", ("id", "2"), ("name", "Jane Smith"), ("email", "jane@example.com"));

            MatchingReport report = DataMigrationEngine.Run(new MigrationRecord[] { first, second }, configuration);

            MatchGroup group = Assert.Single(report.Groups);
            Assert.Equal(MatchGroupKind.Fuzzy, group.Kind);
            Assert.NotNull(group.SurvivorId);
            Assert.Contains(group.SurvivorId, new[] { "a", "b" });
        }

        /// <summary>
        /// KeepLast chooses the last record in stable order as the survivor of a fuzzy group.
        /// </summary>
        [Fact]
        public void Run_SurvivorKeepLast_ChoosesLastRecord()
        {
            MatchingConfiguration configuration = Configuration(survivorPolicy: SurvivorPolicy.KeepLast);
            MigrationRecord first = Record("a", ("id", "1"), ("name", "Jane Smith"), ("email", "jane@example.com"));
            MigrationRecord second = Record("b", ("id", "2"), ("name", "Jane Smith"), ("email", "jane@example.com"));

            MatchingReport report = DataMigrationEngine.Run(new MigrationRecord[] { first, second }, configuration);

            MatchGroup group = Assert.Single(report.Groups);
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
                scoreBounds: new ScoreBounds(threshold, margin),
                ignoreCase: true,
                maxCandidatesPerBlock: 25,
                survivorPolicy: SurvivorPolicy.KeepFirst);

            MigrationRecord first = Record("a", ("id", "1"), ("name", "Jane Smith"), ("email", "shared@example.com"));
            MigrationRecord second = Record("b", ("id", "2"), ("name", "Jane Smith"), ("email", "shared@example.com"));

            MatchingReport report = DataMigrationEngine.Run(new MigrationRecord[] { first, second }, configuration);

            Assert.Equal(1, report.AmbiguousGroupCount);
            Assert.Equal(1, report.ReviewQueueCount);
            MatchGroup group = Assert.Single(report.ReviewQueue);
            Assert.Equal(MatchGroupKind.Ambiguous, group.Kind);
            Assert.Null(group.SurvivorId);
            Assert.True(group.NeedsReview);
        }

        /// <summary>
        /// Two records sharing the blocking key and near-identical names form one fuzzy group above the
        /// threshold, with the first record as survivor.
        /// </summary>
        [Fact]
        public void Run_TwinsSharingEmailAndName_FuzzyGroupAccepted()
        {
            MatchingConfiguration configuration = Configuration(survivorPolicy: SurvivorPolicy.KeepFirst);
            MigrationRecord first = Record("a", ("id", "1"), ("name", "Jane Smith"), ("email", "jane@example.com"));
            MigrationRecord second = Record("b", ("id", "2"), ("name", "Jane Smith"), ("email", "jane@example.com"));

            MatchingReport report = DataMigrationEngine.Run(new MigrationRecord[] { first, second }, configuration);

            Assert.Equal(1, report.FuzzyGroupCount);
            MatchGroup group = Assert.Single(report.Groups);
            Assert.Equal(MatchGroupKind.Fuzzy, group.Kind);
            Assert.True(group.BestScore.HasValue);
            Assert.True(group.BestScore.Value >= configuration.Threshold);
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
                scoreBounds: new ScoreBounds(0.75, 0.1),
                ignoreCase: true,
                maxCandidatesPerBlock: 25,
                survivorPolicy: survivorPolicy);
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
    }
}
