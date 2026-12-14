// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Agents.Terminal
{
    /// <summary>
    /// One open GitHub issue, reduced to what ordering needs.
    /// </summary>
    /// <param name="Number">The issue number.</param>
    /// <param name="Title">The issue title.</param>
    /// <param name="Labels">The label names on the issue.</param>
    /// <param name="CreatedAt">When the issue was created.</param>
    public sealed record QueueIssue(int Number, string Title, IReadOnlyList<string> Labels, DateTimeOffset CreatedAt);

    /// <summary>
    /// Orders issues the way work should be picked: type, then severity, then oldest first.
    /// </summary>
    public static class IssueQueue
    {
        private const string SecurityLabel = "security";
        private const string BugLabel = "bug";
        private const string DocumentationLabel = "documentation";
        private const int SecurityRank = 0;
        private const int BugRank = 1;
        private const int OtherRank = 2;
        private const int DocumentationRank = 3;
        private const int NoSeverityRank = 4;

        private static readonly Dictionary<string, int> SeverityRanks = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "severity:critical", 0 },
            { "sev-1", 0 },
            { "severity:high", 1 },
            { "sev-2", 1 },
            { "severity:medium", 2 },
            { "sev-3", 2 },
            { "severity:low", 3 },
            { "sev-4", 3 }
        };

        /// <summary>
        /// Drops issues that carry a skip label and sorts the rest.
        /// </summary>
        /// <param name="issues">The open issues.</param>
        /// <param name="skipLabels">Labels that take an issue out of the queue (for example on-hold); compared without regard to case.</param>
        /// <returns>
        /// The issues by type rank (security, bug, other, documentation; documentation wins over the others), then severity
        /// rank (critical, high, medium, low, none; the most severe label on the issue counts), then oldest first.
        /// </returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static IReadOnlyList<QueueIssue> Order(IReadOnlyList<QueueIssue> issues, IReadOnlyCollection<string> skipLabels)
        {
            if (issues == null)
            {
                throw new ArgumentNullException(nameof(issues));
            }

            if (skipLabels == null)
            {
                throw new ArgumentNullException(nameof(skipLabels));
            }

            HashSet<string> skip = new HashSet<string>(skipLabels, StringComparer.OrdinalIgnoreCase);
            return issues
                .Where(issue => !issue.Labels.Any(label => skip.Contains(label)))
                .OrderBy(issue => TypeRank(issue.Labels))
                .ThenBy(issue => SeverityRank(issue.Labels))
                .ThenBy(issue => issue.CreatedAt)
                .ThenBy(issue => issue.Number)
                .ToList();
        }

        private static int TypeRank(IReadOnlyList<string> labels)
        {
            if (HasLabel(labels, DocumentationLabel))
            {
                return DocumentationRank;
            }

            if (HasLabel(labels, SecurityLabel))
            {
                return SecurityRank;
            }

            if (HasLabel(labels, BugLabel))
            {
                return BugRank;
            }

            return OtherRank;
        }

        private static int SeverityRank(IReadOnlyList<string> labels)
        {
            int best = NoSeverityRank;
            foreach (string label in labels)
            {
                int rank;
                if (SeverityRanks.TryGetValue(label, out rank) && rank < best)
                {
                    best = rank;
                }
            }

            return best;
        }

        private static bool HasLabel(IReadOnlyList<string> labels, string wanted)
        {
            return labels.Any(label => string.Equals(label, wanted, StringComparison.OrdinalIgnoreCase));
        }
    }
}
