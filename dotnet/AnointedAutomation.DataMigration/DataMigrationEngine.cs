// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AnointedAutomation.DataQuality;
using AnointedAutomation.Matching;

namespace AnointedAutomation.DataMigration
{
    /// <summary>
    /// Exact and fuzzy entity matching for data migration. Records are matched by configurable exact identifier
    /// fields, then by normalized composite blocking keys and bounded fuzzy candidate scoring. Nothing is merged
    /// automatically unless the survivor policy expressly authorizes it; ambiguous and manual groups go to a
    /// review queue with a typed decision contract.
    /// </summary>
    public sealed class DataMigrationEngine
    {
        /// <summary>Creates an engine. All members are static, so instances are not required.</summary>
        private DataMigrationEngine()
        {
        }

        /// <summary>
        /// Matches every record once and returns deterministic reviewable groups. Input records are never mutated
        /// and comparisons are bounded by blocking, so the work is linear in the number of records plus the size of
        /// each block, never all-pairs over the full input.
        /// </summary>
        /// <param name="records">The source records to match, in stable order.</param>
        /// <param name="configuration">The matching configuration; exact ids, blocking keys, fuzzy fields, threshold, ambiguity margin and survivor policy.</param>
        /// <returns>A matching report with exact, fuzzy, ambiguous, rejected and unmatched groups.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="records"/> or <paramref name="configuration"/> is null.</exception>
        public static MatchingReport Run(IReadOnlyList<MigrationRecord> records, MatchingConfiguration configuration)
        {
            if (object.ReferenceEquals(records, null))
            {
                throw new ArgumentNullException(nameof(records));
            }

            if (object.ReferenceEquals(configuration, null))
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            List<MigrationRecord> snapshot = new List<MigrationRecord>(records);
            HashSet<string> matchedIds = new HashSet<string>(StringComparer.Ordinal);
            List<MatchGroup> groups = new List<MatchGroup>();
            int totalComparisons = 0;

            if (configuration.ExactIdFields.Count > 0)
            {
                AddExactGroups(snapshot, configuration, matchedIds, groups);
            }

            AddFuzzyGroups(snapshot, configuration, matchedIds, groups, ref totalComparisons);

            foreach (MigrationRecord record in snapshot.Where(record => !matchedIds.Contains(record.SourceId)))
            {
                groups.Add(new MatchGroup(
                    "unmatched:" + record.SourceId,
                    new MigrationRecord[] { record },
                    MatchGroupKind.Unmatched,
                    null,
                    new MatchGroup.MatchGroupScore(null, 0),
                    Array.Empty<FieldContribution>(),
                    Array.Empty<EntityDecision>()));
            }

            List<MatchGroup> reviewQueue = groups.Where(group => group.NeedsReview).ToList();
            List<string> rules = BuildRules(configuration);

            return new MatchingReport(
                "1.0.0",
                rules,
                groups,
                reviewQueue,
                totalComparisons);
        }

        private static void AddExactGroups(
            List<MigrationRecord> snapshot,
            MatchingConfiguration configuration,
            HashSet<string> matchedIds,
            List<MatchGroup> groups)
        {
            Dictionary<string, List<int>> byKey = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            List<string> keyOrder = new List<string>();

            for (int index = 0; index < snapshot.Count; index++)
            {
                MigrationRecord record = snapshot[index];
                string[]? keyValues = ReadExactKey(record, configuration.ExactIdFields);
                if (keyValues == null)
                {
                    continue;
                }

                string groupKey = string.Join("\u001F", keyValues);
                if (!byKey.TryGetValue(groupKey, out List<int>? members))
                {
                    members = new List<int>();
                    byKey[groupKey] = members;
                    keyOrder.Add(groupKey);
                }

                members.Add(index);
            }

            for (int keyIndex = 0; keyIndex < keyOrder.Count; keyIndex++)
            {
                List<int> members = byKey[keyOrder[keyIndex]];
                if (members.Count < 2)
                {
                    continue;
                }

                List<MigrationRecord> memberRecords = members.Select(index => snapshot[index]).ToList();
                string? survivorId = PickSurvivor(memberRecords, configuration.SurvivorPolicy, null);
                MatchGroupKind kind = configuration.SurvivorPolicy == SurvivorPolicy.Manual ? MatchGroupKind.Manual : MatchGroupKind.Exact;

                groups.Add(new MatchGroup(
                    "exact:" + keyOrder[keyIndex],
                    memberRecords,
                    kind,
                    survivorId,
                    new MatchGroup.MatchGroupScore(null, 0),
                    Array.Empty<FieldContribution>(),
                    Array.Empty<EntityDecision>()));

                foreach (MigrationRecord member in memberRecords)
                {
                    matchedIds.Add(member.SourceId);
                }
            }
        }

        private static void AddFuzzyGroups(
            List<MigrationRecord> snapshot,
            MatchingConfiguration configuration,
            HashSet<string> matchedIds,
            List<MatchGroup> groups,
            ref int totalComparisons)
        {
            if (configuration.BlockingFields.Count == 0 || configuration.FuzzyFields.Count == 0)
            {
                return;
            }

            GroupSink sink = new GroupSink(groups, matchedIds);
            (List<IReadOnlyDictionary<string, string?>> BlockingRows, List<int> RowToRecord) blocking = BuildBlockingRows(snapshot, configuration, matchedIds);
            DuplicateReport blockingReport = DataQualityEngine.FindDuplicates(blocking.BlockingRows, configuration.BlockingFields);
            MatchScorer<MigrationRecord> scorer = new MatchScorer<MigrationRecord>(
                configuration.FuzzyFields,
                record => record.SourceId,
                configuration.Threshold,
                configuration.AmbiguityMargin,
                configuration.IgnoreCase);

            for (int groupIndex = 0; groupIndex < blockingReport.Groups.Count; groupIndex++)
            {
                ScoreAndAddGroup(snapshot, blocking.RowToRecord, blockingReport.Groups[groupIndex], scorer, configuration, sink);
            }

            totalComparisons += sink.Comparisons;
        }

        private static (List<IReadOnlyDictionary<string, string?>> BlockingRows, List<int> RowToRecord) BuildBlockingRows(
            List<MigrationRecord> snapshot,
            MatchingConfiguration configuration,
            HashSet<string> matchedIds)
        {
            List<IReadOnlyDictionary<string, string?>> blockingRows = new List<IReadOnlyDictionary<string, string?>>(snapshot.Count);
            List<int> rowToRecord = new List<int>(snapshot.Count);

            for (int index = 0; index < snapshot.Count; index++)
            {
                MigrationRecord record = snapshot[index];
                if (matchedIds.Contains(record.SourceId))
                {
                    continue;
                }

                Dictionary<string, string?> row = new Dictionary<string, string?>(configuration.BlockingFields.Count, StringComparer.Ordinal);
                for (int fieldIndex = 0; fieldIndex < configuration.BlockingFields.Count; fieldIndex++)
                {
                    row[configuration.BlockingFields[fieldIndex]] = record.Fields.TryGetValue(configuration.BlockingFields[fieldIndex], out string? value) ? value : null;
                }

                blockingRows.Add(row);
                rowToRecord.Add(index);
            }

            return (blockingRows, rowToRecord);
        }

        private static List<MigrationRecord> BuildMembers(List<MigrationRecord> snapshot, List<int> rowToRecord, DuplicateGroup duplicateGroup)
        {
            List<MigrationRecord> members = new List<MigrationRecord>(duplicateGroup.Rows.Count);
            for (int rowIndex = 0; rowIndex < duplicateGroup.Rows.Count; rowIndex++)
            {
                members.Add(snapshot[rowToRecord[duplicateGroup.Rows[rowIndex]]]);
            }

            return members;
        }

        private static List<string> BuildRules(MatchingConfiguration configuration)
        {
            List<string> rules = new List<string>();
            rules.Add("engine-version=" + "1.0.0");
            rules.Add("exact-id-fields=" + string.Join(",", configuration.ExactIdFields));
            rules.Add("blocking-fields=" + string.Join(",", configuration.BlockingFields));
            rules.Add("fuzzy-fields=" + string.Join(",", configuration.FuzzyFields.Select(field => field.Name)));
            rules.Add("threshold=" + configuration.Threshold.ToString(CultureInfo.InvariantCulture));
            rules.Add("ambiguity-margin=" + configuration.AmbiguityMargin.ToString(CultureInfo.InvariantCulture));
            rules.Add("ignore-case=" + configuration.IgnoreCase);
            rules.Add("max-candidates-per-block=" + configuration.MaxCandidatesPerBlock);
            rules.Add("survivor-policy=" + configuration.SurvivorPolicy);
            return rules;
        }

        private static (MatchGroupKind Kind, string? SurvivorId) DecideKindAndSurvivor(PairScore best, IReadOnlyList<MigrationRecord> members, MatchingConfiguration configuration)
        {
            if (best.AcceptedCount == 0)
            {
                return (MatchGroupKind.Rejected, null);
            }

            if (best.AcceptedCount >= 2 && best.BestScore.HasValue && best.SecondBest.HasValue && best.BestScore.Value - best.SecondBest.Value <= configuration.AmbiguityMargin)
            {
                return (MatchGroupKind.Ambiguous, null);
            }

            return (MatchGroupKind.Fuzzy, PickSurvivor(members, configuration.SurvivorPolicy, best.BestIndex));
        }

        private static void MarkMatched(IReadOnlyList<MigrationRecord> members, HashSet<string> matchedIds)
        {
            foreach (MigrationRecord member in members)
            {
                matchedIds.Add(member.SourceId);
            }
        }

        private static string? PickSurvivor(IReadOnlyList<MigrationRecord> members, SurvivorPolicy policy, int? preferredIndex)
        {
            switch (policy)
            {
                case SurvivorPolicy.KeepFirst:
                    return members[0].SourceId;
                case SurvivorPolicy.KeepLast:
                    return members[members.Count - 1].SourceId;
                case SurvivorPolicy.KeepHighestScore:
                    return preferredIndex.HasValue ? members[preferredIndex.Value].SourceId : members[0].SourceId;
                case SurvivorPolicy.Manual:
                    return null;
                default:
                    throw new InvalidOperationException("The survivor policy '" + policy + "' is not supported.");
            }
        }

        private static string[]? ReadExactKey(MigrationRecord record, IReadOnlyList<string> exactIdFields)
        {
            string[] values = new string[exactIdFields.Count];
            for (int index = 0; index < exactIdFields.Count; index++)
            {
                if (!record.Fields.TryGetValue(exactIdFields[index], out string? value) || string.IsNullOrWhiteSpace(value))
                {
                    return null;
                }

                values[index] = value;
            }

            return values;
        }

        private static void ScoreAndAddGroup(
            List<MigrationRecord> snapshot,
            List<int> rowToRecord,
            DuplicateGroup duplicateGroup,
            MatchScorer<MigrationRecord> scorer,
            MatchingConfiguration configuration,
            GroupSink sink)
        {
            List<MigrationRecord> members = BuildMembers(snapshot, rowToRecord, duplicateGroup);

            if (members.Count > configuration.MaxCandidatesPerBlock)
            {
                members = members.GetRange(0, configuration.MaxCandidatesPerBlock);
            }

            MatchGroup group = ScoreBlock(members, scorer, configuration);
            sink.Groups.Add(group);
            sink.Comparisons += group.Comparisons;
            MarkMatched(members, sink.MatchedIds);
        }

        private sealed class GroupSink
        {
            public GroupSink(List<MatchGroup> groups, HashSet<string> matchedIds)
            {
                Groups = groups;
                MatchedIds = matchedIds;
            }

            public int Comparisons { get; set; }
            public List<MatchGroup> Groups { get; }
            public HashSet<string> MatchedIds { get; }
        }

        private static PairScore ScoreBestPair(
            IReadOnlyList<MigrationRecord> members,
            MatchScorer<MigrationRecord> scorer,
            MatchingConfiguration configuration)
        {
            BestPairState state = new BestPairState { Contributions = Array.Empty<FieldContribution>() };

            for (int first = 0; first < members.Count - 1; first++)
            {
                for (int second = first + 1; second < members.Count; second++)
                {
                    state.Comparisons++;
                    if (state.Comparisons > 1000)
                    {
                        return ToPairScore(state);
                    }

                    UpdateBestPair(ref state, members[first], members[second], scorer, configuration.Threshold, first);
                }
            }

            return ToPairScore(state);
        }

        private static MatchGroup ScoreBlock(
            IReadOnlyList<MigrationRecord> members,
            MatchScorer<MigrationRecord> scorer,
            MatchingConfiguration configuration)
        {
            PairScore best = ScoreBestPair(members, scorer, configuration);
            (MatchGroupKind kind, string? survivorId) = DecideKindAndSurvivor(best, members, configuration);

            return new MatchGroup(
                "fuzzy:" + members[0].SourceId,
                members,
                kind,
                survivorId,
                new MatchGroup.MatchGroupScore(best.BestScore, best.Comparisons),
                best.Contributions,
                Array.Empty<EntityDecision>());
        }

        private static PairScore ToPairScore(BestPairState state)
        {
            return new PairScore(state.Comparisons, state.AcceptedCount, state.BestScore, state.BestIndex, state.SecondBest, state.Contributions);
        }

        private static void UpdateBestPair(
            ref BestPairState state,
            MigrationRecord query,
            MigrationRecord candidate,
            MatchScorer<MigrationRecord> scorer,
            double threshold,
            int queryIndex)
        {
            MatchCandidate<MigrationRecord> scored = scorer.Score(query, candidate);
            double? score = scored.Score;
            if (!score.HasValue)
            {
                return;
            }

            if (score.Value >= threshold)
            {
                state.AcceptedCount++;
                if (!state.BestScore.HasValue || score.Value > state.BestScore.Value)
                {
                    state.SecondBest = state.BestScore;
                    state.BestScore = score.Value;
                    state.BestIndex = queryIndex;
                    state.Contributions = scored.Contributions;
                }
                else if (!state.SecondBest.HasValue || score.Value > state.SecondBest.Value)
                {
                    state.SecondBest = score.Value;
                }
            }
        }
    }

    /// <summary>
    /// Running best-pair state accumulated while scanning one blocking block.
    /// </summary>
    internal struct BestPairState
    {
        /// <summary>Gets or sets the number of accepted scores.</summary>
        public int AcceptedCount { get; set; }

        /// <summary>Gets or sets the index of the record involved in the best score.</summary>
        public int BestIndex { get; set; }

        /// <summary>Gets or sets the best score.</summary>
        public double? BestScore { get; set; }

        /// <summary>Gets or sets the number of comparisons performed.</summary>
        public int Comparisons { get; set; }

        /// <summary>Gets or sets the contributions of the best score.</summary>
        public IReadOnlyList<FieldContribution> Contributions { get; set; }

        /// <summary>Gets or sets the second best score.</summary>
        public double? SecondBest { get; set; }
    }

    /// <summary>
    /// The best scoring pair found within one blocking block.
    /// </summary>
    internal sealed class PairScore
    {
        /// <summary>Creates a pair score.</summary>
        public PairScore(
            int comparisons,
            int acceptedCount,
            double? bestScore,
            int bestIndex,
            double? secondBest,
            IReadOnlyList<FieldContribution> contributions)
        {
            Comparisons = comparisons;
            AcceptedCount = acceptedCount;
            BestScore = bestScore;
            BestIndex = bestIndex;
            SecondBest = secondBest;
            Contributions = contributions;
        }

        /// <summary>Gets the number of accepted scores.</summary>
        public int AcceptedCount { get; }

        /// <summary>Gets the index of the record involved in the best score.</summary>
        public int BestIndex { get; }

        /// <summary>Gets the best score.</summary>
        public double? BestScore { get; }

        /// <summary>Gets the number of comparisons performed.</summary>
        public int Comparisons { get; }

        /// <summary>Gets the contributions of the best score.</summary>
        public IReadOnlyList<FieldContribution> Contributions { get; }

        /// <summary>Gets the second best score.</summary>
        public double? SecondBest { get; }
    }
}
