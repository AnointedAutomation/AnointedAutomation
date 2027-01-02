// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using AnointedAutomation.DataQuality;
using AnointedAutomation.Matching;

namespace AnointedAutomation.DataMigration
{
    /// <summary>
    /// Exact and fuzzy entity matching for data migration. Records are matched by normalized exact identifier
    /// fields, then by normalized composite blocking keys and bounded fuzzy candidate scoring. Nothing is merged
    /// automatically unless the survivor policy expressly authorizes it; ambiguous, incomplete and manual groups go
    /// to a review queue with a typed decision contract.
    /// </summary>
    public sealed class DataMigrationEngine
    {

        private const string AaDuplicateLiteral1 = "fuzzy:";
        /// <summary>The version of the matching rules.</summary>
        private const string EngineVersion = "1.0.0";

        private static readonly WhitespaceCollapseNormalizer KeyWhitespaceNormalizer = new WhitespaceCollapseNormalizer();

        /// <summary>Creates an engine. All members are static, so instances are not required.</summary>
        private DataMigrationEngine()
        {
        }

        /// <summary>
        /// Applies reviewer decisions to a report and returns a new report with updated group kinds, survivors and
        /// review queue. Decisions are validated against the report before anything is applied; nothing is mutated.
        /// </summary>
        /// <param name="report">The matching report to update.</param>
        /// <param name="decisions">The reviewer decisions to apply, in order.</param>
        /// <returns>A new report carrying the updated groups and review queue.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="report"/> or <paramref name="decisions"/> is null, or the list holds a null entry.</exception>
        /// <exception cref="ArgumentException">A decision names a group or member that is not in the report, an Accept decision has no valid survivor, or a non-Accept decision names a survivor.</exception>
        public static MatchingReport ApplyDecisions(MatchingReport report, IReadOnlyList<EntityDecision> decisions)
        {
            if (object.ReferenceEquals(report, null))
            {
                throw new ArgumentNullException(nameof(report));
            }

            if (object.ReferenceEquals(decisions, null))
            {
                throw new ArgumentNullException(nameof(decisions));
            }

            Dictionary<string, MatchGroup> groupsById = BuildGroupById(report.Groups);
            Dictionary<string, List<EntityDecision>> decisionsByGroup = BuildDecisionsByGroup(decisions, groupsById);
            List<MatchGroup> updatedGroups = new List<MatchGroup>(report.Groups.Count);
            foreach (MatchGroup group in report.Groups)
            {
                if (decisionsByGroup.TryGetValue(group.GroupId, out List<EntityDecision>? appliedDecisions))
                {
                    updatedGroups.Add(ApplyGroupDecisions(group, appliedDecisions));
                }
                else
                {
                    updatedGroups.Add(group);
                }
            }

            List<MatchGroup> reviewQueue = updatedGroups.Where(group => group.NeedsReview).ToList();
            return new MatchingReport(
                report.EngineVersion,
                report.Rules,
                updatedGroups,
                reviewQueue,
                report.TotalComparisons,
                report.TruncatedBlockCount);
        }

        /// <summary>
        /// Scores probable duplicate pairs within normalized blocking blocks. Rows are grouped by the configured
        /// blocking fields and only pairs inside a block are scored. A block over MaxCandidatesPerBlock or a block
        /// that reaches MaxComparisonsPerBlock is not compared all-pairs: it is counted in <paramref name="truncatedBlockCount"/>
        /// and contributes no pairs, so the caller can report it for review. Input records are never mutated.
        /// Exact id fields are not included; use Run when exact groups are also needed.
        /// </summary>
        /// <param name="records">The records to score, in stable order.</param>
        /// <param name="configuration">The matching configuration; blocking fields, fuzzy fields, threshold, ambiguity margin, bounds and ignore case.</param>
        /// <param name="cancellationToken">Cancellation token checked before each block and while scoring pairs.</param>
        /// <param name="truncatedBlockCount">The number of blocks that exceeded a bound and were not scored.</param>
        /// <returns>The accepted pairs, each with its source ids and score.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="records"/> or <paramref name="configuration"/> is null.</exception>
        /// <exception cref="OperationCanceledException">The token was canceled before a block was scored.</exception>
        public static IReadOnlyList<ProbableDuplicatePair> FindProbableDuplicatePairs(
            IReadOnlyList<MigrationRecord> records,
            MatchingConfiguration configuration,
            CancellationToken cancellationToken,
            out int truncatedBlockCount)
        {
            if (object.ReferenceEquals(records, null))
            {
                throw new ArgumentNullException(nameof(records));
            }

            if (object.ReferenceEquals(configuration, null))
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            if (configuration.BlockingFields.Count == 0 || configuration.FuzzyFields.Count == 0)
            {
                truncatedBlockCount = 0;
                return Array.Empty<ProbableDuplicatePair>();
            }

            cancellationToken.ThrowIfCancellationRequested();
            List<MigrationRecord> snapshot = new List<MigrationRecord>(records);
            (List<IReadOnlyDictionary<string, string?>> BlockingRows, List<int> RowToRecord) blocking =
                BuildBlockingRows(snapshot, configuration, new HashSet<string>(StringComparer.Ordinal));
            DuplicateReport blockingReport = DataQualityEngine.FindDuplicates(blocking.BlockingRows, configuration.BlockingFields);
            MatchScorer<MigrationRecord> scorer = new MatchScorer<MigrationRecord>(
                configuration.FuzzyFields,
                record => record.SourceId,
                configuration.Threshold,
                configuration.AmbiguityMargin,
                configuration.IgnoreCase);
            List<ProbableDuplicatePair> pairs = new List<ProbableDuplicatePair>();
            int truncated = 0;
            for (int groupIndex = 0; groupIndex < blockingReport.Groups.Count; groupIndex++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                List<MigrationRecord> members = BuildMembers(snapshot, blocking.RowToRecord, blockingReport.Groups[groupIndex]);
                if (members.Count > configuration.MaxCandidatesPerBlock)
                {
                    truncated++;
                    continue;
                }

                BlockEvaluation evaluation = ScoreBlockPairs(members, scorer, configuration);
                if (evaluation.ComparisonLimitReached)
                {
                    truncated++;
                    continue;
                }

                foreach (AcceptedEdge edge in evaluation.AcceptedEdges)
                {
                    pairs.Add(new ProbableDuplicatePair(members[edge.FirstIndex].SourceId, members[edge.SecondIndex].SourceId, edge.Score));
                }
            }

            truncatedBlockCount = truncated;
            return pairs;
        }

        /// <summary>
        /// Matches every record once and returns deterministic reviewable groups. Input records are never mutated
        /// and comparisons are bounded by blocking and the configured per-block comparison bound, so the work is
        /// never all-pairs over the full input. A block over a bound is routed to the review queue without dropping
        /// any record.
        /// </summary>
        /// <param name="records">The source records to match, in stable order.</param>
        /// <param name="configuration">The matching configuration; exact ids, blocking keys, fuzzy fields, threshold, ambiguity margin, bounds and survivor policy.</param>
        /// <returns>A matching report with exact, fuzzy, ambiguous, rejected, incomplete and unmatched groups.</returns>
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
            HashSet<string> assignedIds = new HashSet<string>(StringComparer.Ordinal);
            List<MatchGroup> groups = new List<MatchGroup>();

            if (configuration.ExactIdFields.Count > 0)
            {
                AddExactGroups(snapshot, configuration, assignedIds, groups);
            }

            (int Comparisons, int TruncatedBlocks) fuzzy = AddFuzzyGroups(snapshot, configuration, assignedIds, groups);
            AddUnmatchedGroups(snapshot, assignedIds, groups);

            List<MatchGroup> reviewQueue = groups.Where(group => group.NeedsReview).ToList();
            List<string> rules = BuildRules(configuration);
            return new MatchingReport(
                EngineVersion,
                rules,
                groups,
                reviewQueue,
                fuzzy.Comparisons,
                fuzzy.TruncatedBlocks);
        }

        private static (int Comparisons, bool Truncated) AddBlockGroups(
            List<MigrationRecord> members,
            MatchScorer<MigrationRecord> scorer,
            MatchingConfiguration configuration,
            List<MatchGroup> groups,
            HashSet<string> assignedIds)
        {
            if (members.Count > configuration.MaxCandidatesPerBlock)
            {
                AddIncompleteGroup(
                    members,
                    groups,
                    assignedIds,
                    0,
                    null,
                    Array.Empty<FieldContribution>());
                return (0, true);
            }

            BlockEvaluation evaluation = ScoreBlockPairs(members, scorer, configuration);
            if (evaluation.ComparisonLimitReached)
            {
                AddIncompleteGroup(
                    members,
                    groups,
                    assignedIds,
                    evaluation.Comparisons,
                    evaluation.BestObservedScore,
                    evaluation.BestObservedContributions);
                return (evaluation.Comparisons, false);
            }

            if (evaluation.AcceptedEdges.Count == 0)
            {
                groups.Add(new MatchGroup(
                    AaDuplicateLiteral1 + members[0].SourceId,
                    members,
                    MatchGroupKind.Rejected,
                    null,
                    new MatchGroup.MatchGroupScore(evaluation.BestObservedScore, evaluation.Comparisons),
                    evaluation.BestObservedContributions,
                    Array.Empty<EntityDecision>()));
                MarkAssigned(members, assignedIds);
                return (evaluation.Comparisons, false);
            }

            List<List<int>> components = CollectComponents(members.Count, evaluation.AcceptedEdges);
            foreach (List<int> component in components)
            {
                AddComponentGroup(component, members, evaluation, configuration, groups, assignedIds);
            }

            return (evaluation.Comparisons, false);
        }

        private static void AddComponentGroup(
            List<int> component,
            List<MigrationRecord> members,
            BlockEvaluation evaluation,
            MatchingConfiguration configuration,
            List<MatchGroup> groups,
            HashSet<string> assignedIds)
        {
            List<MigrationRecord> componentMembers = new List<MigrationRecord>(component.Count);
            foreach (int memberIndex in component)
            {
                componentMembers.Add(members[memberIndex]);
            }

            HashSet<int> memberIndices = new HashSet<int>(component);
            AcceptedEdge bestEdge = FindBestEdge(evaluation.AcceptedEdges, memberIndices);
            bool ambiguous = HasAmbiguity(
                members.Count,
                component,
                evaluation.AcceptedEdges,
                memberIndices,
                configuration.AmbiguityMargin);
            MatchGroupKind kind;
            string? survivorId;
            if (ambiguous)
            {
                kind = MatchGroupKind.Ambiguous;
                survivorId = null;
            }
            else if (configuration.SurvivorPolicy == SurvivorPolicy.Manual)
            {
                kind = MatchGroupKind.Manual;
                survivorId = null;
            }
            else
            {
                kind = MatchGroupKind.Fuzzy;
                int bestFirstComponentIndex = component.IndexOf(bestEdge.FirstIndex);
                int bestSecondComponentIndex = component.IndexOf(bestEdge.SecondIndex);
                survivorId = PickSurvivor(
                    componentMembers,
                    configuration.SurvivorPolicy,
                    bestFirstComponentIndex,
                    bestSecondComponentIndex);
            }

            int componentComparisons = componentMembers.Count * (componentMembers.Count - 1) / 2;
            groups.Add(new MatchGroup(
                AaDuplicateLiteral1 + componentMembers[0].SourceId,
                componentMembers,
                kind,
                survivorId,
                new MatchGroup.MatchGroupScore(bestEdge.Score, componentComparisons),
                bestEdge.Contributions,
                Array.Empty<EntityDecision>()));
            MarkAssigned(componentMembers, assignedIds);
        }

        private static void AddDecisionToGroup(Dictionary<string, List<EntityDecision>> decisionsByGroup, EntityDecision decision)
        {
            if (!decisionsByGroup.TryGetValue(decision.GroupId, out List<EntityDecision>? groupDecisions))
            {
                groupDecisions = new List<EntityDecision>();
                decisionsByGroup[decision.GroupId] = groupDecisions;
            }

            groupDecisions.Add(decision);
        }

        private static void AddExactGroups(
            List<MigrationRecord> snapshot,
            MatchingConfiguration configuration,
            HashSet<string> assignedIds,
            List<MatchGroup> groups)
        {
            Dictionary<string, List<int>> byKey = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            List<string> keyOrder = new List<string>();
            for (int index = 0; index < snapshot.Count; index++)
            {
                MigrationRecord record = snapshot[index];
                string[]? keyValues = ReadExactKey(record, configuration.ExactIdFields, configuration.IgnoreCase);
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
                string? survivorId = PickSurvivor(memberRecords, configuration.SurvivorPolicy, null, null);
                MatchGroupKind kind = configuration.SurvivorPolicy == SurvivorPolicy.Manual ? MatchGroupKind.Manual : MatchGroupKind.Exact;
                groups.Add(new MatchGroup(
                    "exact:" + keyOrder[keyIndex],
                    memberRecords,
                    kind,
                    survivorId,
                    new MatchGroup.MatchGroupScore(null, 0),
                    Array.Empty<FieldContribution>(),
                    Array.Empty<EntityDecision>()));
                MarkAssigned(memberRecords, assignedIds);
            }
        }

        private static (int Comparisons, int TruncatedBlocks) AddFuzzyGroups(
            List<MigrationRecord> snapshot,
            MatchingConfiguration configuration,
            HashSet<string> assignedIds,
            List<MatchGroup> groups)
        {
            if (configuration.BlockingFields.Count == 0 || configuration.FuzzyFields.Count == 0)
            {
                return (0, 0);
            }

            (List<IReadOnlyDictionary<string, string?>> BlockingRows, List<int> RowToRecord) blocking = BuildBlockingRows(snapshot, configuration, assignedIds);
            DuplicateReport blockingReport = DataQualityEngine.FindDuplicates(blocking.BlockingRows, configuration.BlockingFields);
            MatchScorer<MigrationRecord> scorer = new MatchScorer<MigrationRecord>(
                configuration.FuzzyFields,
                record => record.SourceId,
                configuration.Threshold,
                configuration.AmbiguityMargin,
                configuration.IgnoreCase);
            int comparisons = 0;
            int truncatedBlocks = 0;
            for (int groupIndex = 0; groupIndex < blockingReport.Groups.Count; groupIndex++)
            {
                List<MigrationRecord> members = BuildMembers(snapshot, blocking.RowToRecord, blockingReport.Groups[groupIndex]);
                (int Comparisons, bool Truncated) block = AddBlockGroups(members, scorer, configuration, groups, assignedIds);
                comparisons += block.Comparisons;
                if (block.Truncated)
                {
                    truncatedBlocks++;
                }
            }

            return (comparisons, truncatedBlocks);
        }

        private static void AddIncompleteGroup(
            List<MigrationRecord> members,
            List<MatchGroup> groups,
            HashSet<string> assignedIds,
            int comparisons,
            double? bestScore,
            IReadOnlyList<FieldContribution> contributions)
        {
            groups.Add(new MatchGroup(
                AaDuplicateLiteral1 + members[0].SourceId,
                members,
                MatchGroupKind.Incomplete,
                null,
                new MatchGroup.MatchGroupScore(bestScore, comparisons),
                contributions,
                Array.Empty<EntityDecision>()));
            MarkAssigned(members, assignedIds);
        }

        private static void AddUnmatchedGroups(
            List<MigrationRecord> snapshot,
            HashSet<string> assignedIds,
            List<MatchGroup> groups)
        {
            foreach (MigrationRecord record in snapshot)
            {
                if (assignedIds.Contains(record.SourceId))
                {
                    continue;
                }

                groups.Add(new MatchGroup(
                    "unmatched:" + record.SourceId,
                    new MigrationRecord[] { record },
                    MatchGroupKind.Unmatched,
                    null,
                    new MatchGroup.MatchGroupScore(null, 0),
                    Array.Empty<FieldContribution>(),
                    Array.Empty<EntityDecision>()));
            }
        }

        private static MatchGroup ApplyGroupDecisions(MatchGroup group, List<EntityDecision> appliedDecisions)
        {
            List<EntityDecision> combinedDecisions = new List<EntityDecision>(group.Decisions.Count + appliedDecisions.Count);
            combinedDecisions.AddRange(group.Decisions);
            combinedDecisions.AddRange(appliedDecisions);
            bool isExactGroup = group.Kind == MatchGroupKind.Exact ||
                group.GroupId.StartsWith("exact:", StringComparison.Ordinal);
            MatchGroupKind kind = group.Kind;
            string? survivorId = group.SurvivorId;
            foreach (EntityDecision decision in appliedDecisions)
            {
                switch (decision.Decision)
                {
                    case ReviewDecision.Accept:
                        kind = isExactGroup ? MatchGroupKind.Exact : MatchGroupKind.Fuzzy;
                        survivorId = decision.SurvivorId;
                        break;
                    case ReviewDecision.Reject:
                        kind = MatchGroupKind.Rejected;
                        survivorId = null;
                        break;
                    case ReviewDecision.Ambiguous:
                        kind = MatchGroupKind.Ambiguous;
                        survivorId = null;
                        break;
                    case ReviewDecision.Defer:
                        break;
                    default:
                        throw new InvalidOperationException("The review decision '" + decision.Decision + "' is not supported.");
                }
            }

            return new MatchGroup(
                group.GroupId,
                group.Members,
                kind,
                survivorId,
                new MatchGroup.MatchGroupScore(group.BestScore, group.Comparisons),
                group.TopContributions,
                combinedDecisions);
        }

        private static (List<IReadOnlyDictionary<string, string?>> BlockingRows, List<int> RowToRecord) BuildBlockingRows(
            List<MigrationRecord> snapshot,
            MatchingConfiguration configuration,
            HashSet<string> assignedIds)
        {
            List<IReadOnlyDictionary<string, string?>> blockingRows = new List<IReadOnlyDictionary<string, string?>>(snapshot.Count);
            List<int> rowToRecord = new List<int>(snapshot.Count);
            for (int index = 0; index < snapshot.Count; index++)
            {
                MigrationRecord record = snapshot[index];
                if (assignedIds.Contains(record.SourceId))
                {
                    continue;
                }

                Dictionary<string, string?> row = new Dictionary<string, string?>(configuration.BlockingFields.Count, StringComparer.Ordinal);
                for (int fieldIndex = 0; fieldIndex < configuration.BlockingFields.Count; fieldIndex++)
                {
                    string field = configuration.BlockingFields[fieldIndex];
                    if (record.Fields.TryGetValue(field, out string? rawValue) && !string.IsNullOrWhiteSpace(rawValue))
                    {
                        row[field] = NormalizeKeyValue(rawValue, configuration.IgnoreCase);
                    }
                    else
                    {
                        row[field] = null;
                    }
                }

                blockingRows.Add(row);
                rowToRecord.Add(index);
            }

            return (blockingRows, rowToRecord);
        }

        private static Dictionary<string, List<EntityDecision>> BuildDecisionsByGroup(
            IReadOnlyList<EntityDecision> decisions,
            Dictionary<string, MatchGroup> groupsById)
        {
            Dictionary<string, List<EntityDecision>> decisionsByGroup = new Dictionary<string, List<EntityDecision>>(StringComparer.Ordinal);
            for (int index = 0; index < decisions.Count; index++)
            {
                EntityDecision decision = decisions[index];
                if (object.ReferenceEquals(decision, null))
                {
                    throw new ArgumentNullException(nameof(decisions), "The decisions list holds a null entry.");
                }

                ValidateDecision(decision, groupsById, nameof(decisions));
                AddDecisionToGroup(decisionsByGroup, decision);
            }

            return decisionsByGroup;
        }

        private static Dictionary<string, MatchGroup> BuildGroupById(IReadOnlyList<MatchGroup> groups)
        {
            Dictionary<string, MatchGroup> groupsById = new Dictionary<string, MatchGroup>(StringComparer.Ordinal);
            foreach (MatchGroup group in groups)
            {
                groupsById[group.GroupId] = group;
            }

            return groupsById;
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
            rules.Add("engine-version=" + EngineVersion);
            rules.Add("exact-id-fields=" + string.Join(",", configuration.ExactIdFields));
            rules.Add("blocking-fields=" + string.Join(",", configuration.BlockingFields));
            rules.Add("fuzzy-fields=" + string.Join(",", configuration.FuzzyFields.Select(field => field.Name)));
            rules.Add("threshold=" + configuration.Threshold.ToString(CultureInfo.InvariantCulture));
            rules.Add("ambiguity-margin=" + configuration.AmbiguityMargin.ToString(CultureInfo.InvariantCulture));
            rules.Add("ignore-case=" + configuration.IgnoreCase);
            rules.Add("max-candidates-per-block=" + configuration.MaxCandidatesPerBlock);
            rules.Add("max-comparisons-per-block=" + configuration.MaxComparisonsPerBlock);
            rules.Add("survivor-policy=" + configuration.SurvivorPolicy);
            return rules;
        }

        private static List<List<int>> CollectComponents(int memberCount, List<AcceptedEdge> acceptedEdges)
        {
            int[] parent = new int[memberCount];
            for (int index = 0; index < memberCount; index++)
            {
                parent[index] = index;
            }

            foreach (AcceptedEdge edge in acceptedEdges)
            {
                UnionRoots(parent, edge.FirstIndex, edge.SecondIndex);
            }

            Dictionary<int, List<int>> byRoot = new Dictionary<int, List<int>>();
            List<int> rootOrder = new List<int>();
            for (int index = 0; index < memberCount; index++)
            {
                int root = FindRoot(parent, index);
                if (!byRoot.TryGetValue(root, out List<int>? component))
                {
                    component = new List<int>();
                    byRoot[root] = component;
                    rootOrder.Add(root);
                }

                component.Add(index);
            }

            List<List<int>> components = new List<List<int>>();
            foreach (int root in rootOrder)
            {
                List<int> component = byRoot[root];
                if (component.Count > 1)
                {
                    components.Add(component);
                }
            }

            return components;
        }

        private static AcceptedEdge FindBestEdge(List<AcceptedEdge> acceptedEdges, HashSet<int> memberIndices)
        {
            AcceptedEdge? bestEdge = null;
            foreach (AcceptedEdge edge in acceptedEdges)
            {
                if (memberIndices.Contains(edge.FirstIndex) && (bestEdge == null || edge.Score > bestEdge.Score))
                {
                    bestEdge = edge;
                }
            }

            if (bestEdge == null)
            {
                throw new InvalidOperationException("A fuzzy component must contain at least one accepted edge.");
            }

            return bestEdge;
        }

        private static int FindRoot(int[] parent, int index)
        {
            int root = index;
            while (parent[root] != root)
            {
                root = parent[root];
            }

            while (parent[index] != index)
            {
                int next = parent[index];
                parent[index] = root;
                index = next;
            }

            return root;
        }

        private static bool HasAmbiguity(
            int memberCount,
            List<int> component,
            List<AcceptedEdge> acceptedEdges,
            HashSet<int> memberIndices,
            double ambiguityMargin)
        {
            double?[] topIncident = new double?[memberCount];
            double?[] secondIncident = new double?[memberCount];
            foreach (AcceptedEdge edge in acceptedEdges)
            {
                if (!memberIndices.Contains(edge.FirstIndex) || !memberIndices.Contains(edge.SecondIndex))
                {
                    continue;
                }

                UpdateIncident(topIncident, secondIncident, edge.FirstIndex, edge.Score);
                UpdateIncident(topIncident, secondIncident, edge.SecondIndex, edge.Score);
            }

            foreach (int memberIndex in component)
            {
                double? top = topIncident[memberIndex];
                double? second = secondIncident[memberIndex];
                if (top.HasValue && second.HasValue && top.Value - second.Value <= ambiguityMargin)
                {
                    return true;
                }
            }

            return false;
        }

        private static int HighestScoreIndex(int? bestFirstIndex, int? bestSecondIndex)
        {
            if (bestFirstIndex.HasValue && bestSecondIndex.HasValue)
            {
                return Math.Min(bestFirstIndex.Value, bestSecondIndex.Value);
            }

            if (bestFirstIndex.HasValue)
            {
                return bestFirstIndex.Value;
            }

            return 0;
        }

        private static void MarkAssigned(IReadOnlyList<MigrationRecord> members, HashSet<string> assignedIds)
        {
            foreach (MigrationRecord member in members)
            {
                assignedIds.Add(member.SourceId);
            }
        }

        private static string NormalizeKeyValue(string value, bool ignoreCase)
        {
            string? collapsed = KeyWhitespaceNormalizer.Normalize(value);
            if (object.ReferenceEquals(collapsed, null))
            {
                throw new InvalidOperationException("A non-null key value normalized to null.");
            }

            string composed = collapsed.Normalize(NormalizationForm.FormC);
            if (ignoreCase)
            {
                return composed.ToUpperInvariant();
            }

            return composed;
        }

        private static string? PickSurvivor(
            IReadOnlyList<MigrationRecord> members,
            SurvivorPolicy policy,
            int? bestFirstIndex,
            int? bestSecondIndex)
        {
            switch (policy)
            {
                case SurvivorPolicy.KeepFirst:
                    return members[0].SourceId;
                case SurvivorPolicy.KeepLast:
                    return members[members.Count - 1].SourceId;
                case SurvivorPolicy.KeepHighestScore:
                    return members[HighestScoreIndex(bestFirstIndex, bestSecondIndex)].SourceId;
                case SurvivorPolicy.Manual:
                    return null;
                default:
                    throw new InvalidOperationException("The survivor policy '" + policy + "' is not supported.");
            }
        }

        private static string[]? ReadExactKey(MigrationRecord record, IReadOnlyList<string> exactIdFields, bool ignoreCase)
        {
            string[] values = new string[exactIdFields.Count];
            for (int index = 0; index < exactIdFields.Count; index++)
            {
                if (!record.Fields.TryGetValue(exactIdFields[index], out string? value) || string.IsNullOrWhiteSpace(value))
                {
                    return null;
                }

                values[index] = NormalizeKeyValue(value, ignoreCase);
            }

            return values;
        }

        private static BlockEvaluation ScoreBlockPairs(
            IReadOnlyList<MigrationRecord> members,
            MatchScorer<MigrationRecord> scorer,
            MatchingConfiguration configuration)
        {
            BlockEvaluation evaluation = new BlockEvaluation();
            for (int first = 0; first < members.Count - 1; first++)
            {
                for (int second = first + 1; second < members.Count; second++)
                {
                    if (!TryScorePair(members, scorer, configuration, first, second, evaluation))
                    {
                        return evaluation;
                    }
                }
            }

            return evaluation;
        }

        private static bool TryScorePair(
            IReadOnlyList<MigrationRecord> members,
            MatchScorer<MigrationRecord> scorer,
            MatchingConfiguration configuration,
            int first,
            int second,
            BlockEvaluation evaluation)
        {
            if (evaluation.Comparisons >= configuration.MaxComparisonsPerBlock)
            {
                evaluation.ComparisonLimitReached = true;
                return false;
            }

            evaluation.Comparisons++;
            MatchCandidate<MigrationRecord> scored = scorer.Score(members[first], members[second]);
            if (!scored.Score.HasValue)
            {
                return true;
            }

            double score = scored.Score.Value;
            if (!evaluation.BestObservedScore.HasValue || score > evaluation.BestObservedScore.Value)
            {
                evaluation.BestObservedScore = score;
                evaluation.BestObservedContributions = scored.Contributions;
            }

            if (score >= configuration.Threshold)
            {
                evaluation.AcceptedEdges.Add(new AcceptedEdge(first, second, score, scored.Contributions));
            }

            return true;
        }

        private static void UnionRoots(int[] parent, int first, int second)
        {
            int firstRoot = FindRoot(parent, first);
            int secondRoot = FindRoot(parent, second);
            if (firstRoot != secondRoot)
            {
                parent[secondRoot] = firstRoot;
            }
        }

        private static void UpdateIncident(double?[] topIncident, double?[] secondIncident, int memberIndex, double score)
        {
            double? currentTop = topIncident[memberIndex];
            if (!currentTop.HasValue || score > currentTop.Value)
            {
                secondIncident[memberIndex] = currentTop;
                topIncident[memberIndex] = score;
                return;
            }

            double? currentSecond = secondIncident[memberIndex];
            if (!currentSecond.HasValue || score > currentSecond.Value)
            {
                secondIncident[memberIndex] = score;
            }
        }

        private static void ValidateDecision(
            EntityDecision decision,
            Dictionary<string, MatchGroup> groupsById,
            string decisions)
        {
            if (!groupsById.TryGetValue(decision.GroupId, out MatchGroup? targetGroup))
            {
                throw new ArgumentException(
                    "The decision group id '" + decision.GroupId + "' does not exist in the report.",
                    decisions);
            }

            bool memberFound = targetGroup.Members.Any(member => string.Equals(member.SourceId, decision.RecordId, StringComparison.Ordinal));
            if (!memberFound)
            {
                throw new ArgumentException(
                    "The decision record id '" + decision.RecordId + "' is not a member of group '" + decision.GroupId + "'.",
                    decisions);
            }

            bool survivorFound = !object.ReferenceEquals(decision.SurvivorId, null) &&
                targetGroup.Members.Any(member => string.Equals(member.SourceId, decision.SurvivorId, StringComparison.Ordinal));
            if (decision.Decision == ReviewDecision.Accept)
            {
                if (object.ReferenceEquals(decision.SurvivorId, null))
                {
                    throw new ArgumentException("An Accept decision needs a survivor id.", decisions);
                }

                if (!survivorFound)
                {
                    throw new ArgumentException(
                        "The survivor id '" + decision.SurvivorId + "' is not a member of group '" + decision.GroupId + "'.",
                        decisions);
                }
            }
            else if (!object.ReferenceEquals(decision.SurvivorId, null))
            {
                throw new ArgumentException("Only an Accept decision may name a survivor id.", decisions);
            }
        }

        private sealed class AcceptedEdge
        {
            public AcceptedEdge(int firstIndex, int secondIndex, double score, IReadOnlyList<FieldContribution> contributions)
            {
                FirstIndex = firstIndex;
                SecondIndex = secondIndex;
                Score = score;
                Contributions = contributions;
            }

            public IReadOnlyList<FieldContribution> Contributions { get; }

            public int FirstIndex { get; }

            public double Score { get; }

            public int SecondIndex { get; }
        }

        private sealed class BlockEvaluation
        {
            public BlockEvaluation()
            {
                AcceptedEdges = new List<AcceptedEdge>();
                BestObservedContributions = Array.Empty<FieldContribution>();
            }

            public List<AcceptedEdge> AcceptedEdges { get; }

            public IReadOnlyList<FieldContribution> BestObservedContributions { get; set; }

            public double? BestObservedScore { get; set; }

            public bool ComparisonLimitReached { get; set; }

            public int Comparisons { get; set; }
        }
    }
}
