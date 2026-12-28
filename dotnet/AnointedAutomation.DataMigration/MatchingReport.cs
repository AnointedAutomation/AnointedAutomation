// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace AnointedAutomation.DataMigration
{
    /// <summary>
    /// The deterministic outcome of <see cref="DataMigrationEngine.Run"/>. Every rule and count is derived from
    /// the configuration and the input only; no personal values are recorded.
    /// </summary>
    public sealed class MatchingReport
    {
        private readonly IReadOnlyList<MatchGroup> unmatchedGroups;

        /// <summary>
        /// Creates a matching report and keeps read-only references to its lists.
        /// </summary>
        /// <param name="engineVersion">The version of the matching rules used.</param>
        /// <param name="rules">The rule descriptors used, with no personal values.</param>
        /// <param name="groups">Every match group, in deterministic order.</param>
        /// <param name="reviewQueue">The groups that need a reviewer decision.</param>
        /// <param name="totalComparisons">The total number of candidate comparisons performed.</param>
        /// <exception cref="ArgumentNullException"><paramref name="engineVersion"/>, <paramref name="rules"/>, <paramref name="groups"/> or <paramref name="reviewQueue"/> is null, or a list holds a null entry.</exception>
        /// <exception cref="ArgumentException"><paramref name="engineVersion"/> is empty or white space.</exception>
        public MatchingReport(
            string engineVersion,
            IReadOnlyList<string> rules,
            IReadOnlyList<MatchGroup> groups,
            IReadOnlyList<MatchGroup> reviewQueue,
            int totalComparisons)
            : this(engineVersion, rules, groups, reviewQueue, totalComparisons, 0)
        {
        }

        /// <summary>
        /// Creates a matching report and keeps read-only references to its lists.
        /// </summary>
        /// <param name="engineVersion">The version of the matching rules used.</param>
        /// <param name="rules">The rule descriptors used, with no personal values.</param>
        /// <param name="groups">Every match group, in deterministic order.</param>
        /// <param name="reviewQueue">The groups that need a reviewer decision.</param>
        /// <param name="totalComparisons">The total number of candidate comparisons performed.</param>
        /// <param name="truncatedBlockCount">The number of blocking blocks whose candidate count exceeded the configured bound.</param>
        /// <exception cref="ArgumentNullException"><paramref name="engineVersion"/>, <paramref name="rules"/>, <paramref name="groups"/> or <paramref name="reviewQueue"/> is null, or a list holds a null entry.</exception>
        /// <exception cref="ArgumentException"><paramref name="engineVersion"/> is empty or white space.</exception>
        public MatchingReport(
            string engineVersion,
            IReadOnlyList<string> rules,
            IReadOnlyList<MatchGroup> groups,
            IReadOnlyList<MatchGroup> reviewQueue,
            int totalComparisons,
            int truncatedBlockCount)
        {
            ValidateEngineVersion(engineVersion);
            ValidateRules(rules);
            ValidateGroups(groups);
            ValidateReviewQueue(reviewQueue);
            ValidateTotalComparisons(totalComparisons);
            ValidateTruncatedBlockCount(truncatedBlockCount);

            EngineVersion = engineVersion;
            Rules = CopyRules(rules);
            Groups = groups;
            ReviewQueue = reviewQueue;
            TotalComparisons = totalComparisons;
            TruncatedBlockCount = truncatedBlockCount;

            AmbiguousGroupCount = Groups.Count(group => group.Kind == MatchGroupKind.Ambiguous);
            ExactGroupCount = Groups.Count(group => group.Kind == MatchGroupKind.Exact);
            FuzzyGroupCount = Groups.Count(group => group.Kind == MatchGroupKind.Fuzzy);
            IncompleteGroupCount = Groups.Count(group => group.IsIncomplete);
            ManualGroupCount = Groups.Count(group => group.Kind == MatchGroupKind.Manual);
            RejectedGroupCount = Groups.Count(group => group.Kind == MatchGroupKind.Rejected);
            UnmatchedCount = Groups.Count(group => group.Kind == MatchGroupKind.Unmatched);
            ReviewQueueCount = ReviewQueue.Count;

            // The engine only ever reads records; it never mutates, replaces or removes any source record.
            SourceUnchanged = true;
            unmatchedGroups = Groups.Where(group => group.Kind == MatchGroupKind.Unmatched).ToList();
        }

        /// <summary>Gets the number of ambiguous groups that need a reviewer decision.</summary>
        public int AmbiguousGroupCount { get; }

        /// <summary>Gets the version of the matching rules used.</summary>
        public string EngineVersion { get; }

        /// <summary>Gets the number of exact identifier groups.</summary>
        public int ExactGroupCount { get; }

        /// <summary>Gets the number of fuzzy groups above the threshold with a clear winner.</summary>
        public int FuzzyGroupCount { get; }

        /// <summary>Gets every match group, in deterministic order.</summary>
        public IReadOnlyList<MatchGroup> Groups { get; }

        /// <summary>Gets the number of groups that stopped at a configured bound and need review.</summary>
        public int IncompleteGroupCount { get; }

        /// <summary>Gets the number of manual groups whose survivor a reviewer must choose.</summary>
        public int ManualGroupCount { get; }

        /// <summary>Gets the number of compared groups that did not reach the threshold.</summary>
        public int RejectedGroupCount { get; }

        /// <summary>Gets the groups that need a reviewer decision.</summary>
        public IReadOnlyList<MatchGroup> ReviewQueue { get; }

        /// <summary>Gets the number of groups in the review queue.</summary>
        public int ReviewQueueCount { get; }

        /// <summary>Gets the rule descriptors used, with no personal values.</summary>
        public IReadOnlyList<string> Rules { get; }

        /// <summary>Gets whether the source records were left unchanged.</summary>
        public bool SourceUnchanged { get; }

        /// <summary>Gets the total number of candidate comparisons performed.</summary>
        public int TotalComparisons { get; }

        /// <summary>Gets the number of blocking blocks whose candidate count exceeded the configured bound.</summary>
        public int TruncatedBlockCount { get; }

        /// <summary>Gets the number of unmatched records.</summary>
        public int UnmatchedCount { get; }

        /// <summary>Gets the unmatched groups, each holding one record with no candidate.</summary>
        public IReadOnlyList<MatchGroup> UnmatchedGroups => unmatchedGroups;

        private static List<string> CopyRules(IReadOnlyList<string> rules)
        {
            List<string> copy = new List<string>(rules.Count);
            foreach (string rule in rules)
            {
                if (object.ReferenceEquals(rule, null))
                {
                    throw new ArgumentNullException(nameof(rules), "The rules list holds a null entry.");
                }

                copy.Add(rule);
            }

            return copy;
        }

        private static void ValidateEngineVersion(string engineVersion)
        {
            if (object.ReferenceEquals(engineVersion, null))
            {
                throw new ArgumentNullException(nameof(engineVersion));
            }

            if (string.IsNullOrWhiteSpace(engineVersion))
            {
                throw new ArgumentException("The engine version must not be empty or white space, but it is '" + engineVersion + "'.", nameof(engineVersion));
            }
        }

        private static void ValidateGroups(IReadOnlyList<MatchGroup> groups)
        {
            if (object.ReferenceEquals(groups, null))
            {
                throw new ArgumentNullException(nameof(groups));
            }

            if (groups.Any(group => object.ReferenceEquals(group, null)))
            {
                throw new ArgumentNullException(nameof(groups), "The groups list holds a null entry.");
            }
        }

        private static void ValidateReviewQueue(IReadOnlyList<MatchGroup> reviewQueue)
        {
            if (object.ReferenceEquals(reviewQueue, null))
            {
                throw new ArgumentNullException(nameof(reviewQueue));
            }

            if (reviewQueue.Any(queueEntry => object.ReferenceEquals(queueEntry, null)))
            {
                throw new ArgumentNullException(nameof(reviewQueue), "The review queue holds a null entry.");
            }
        }

        private static void ValidateRules(IReadOnlyList<string> rules)
        {
            if (object.ReferenceEquals(rules, null))
            {
                throw new ArgumentNullException(nameof(rules));
            }
        }

        private static void ValidateTotalComparisons(int totalComparisons)
        {
            if (totalComparisons < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(totalComparisons), "The comparison count must not be negative.");
            }
        }

        private static void ValidateTruncatedBlockCount(int truncatedBlockCount)
        {
            if (truncatedBlockCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(truncatedBlockCount), "The truncated block count must not be negative.");
            }
        }
    }
}
