// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using AnointedAutomation.Matching;

namespace AnointedAutomation.DataMigration
{
    /// <summary>
    /// One reviewable group of records that match by exact key or fuzzy evidence. Members stay in stable source
    /// order and nothing is merged: the survivor is chosen by the survivor policy or left for a reviewer.
    /// </summary>
    public sealed class MatchGroup
    {
        private readonly MatchGroupScore _score;

        /// <summary>
        /// Creates a match group and keeps read-only references to its members, contributions and decisions.
        /// </summary>
        /// <param name="groupId">The stable non-empty group id.</param>
        /// <param name="members">The matched records in stable source order.</param>
        /// <param name="kind">The group kind.</param>
        /// <param name="survivorId">The chosen survivor source id, or null when a reviewer must decide.</param>
        /// <param name="score">The best fuzzy score and comparison total for this group.</param>
        /// <param name="topContributions">The field contributions that drove the best score.</param>
        /// <param name="decisions">The reviewer decisions applied to this group.</param>
        /// <exception cref="ArgumentNullException"><paramref name="groupId"/>, <paramref name="members"/>, <paramref name="topContributions"/> or <paramref name="decisions"/> is null, or a list holds a null entry.</exception>
        /// <exception cref="ArgumentException"><paramref name="groupId"/> is empty or white space, or <paramref name="kind"/> is Unknown.</exception>
        public MatchGroup(
            string groupId,
            IReadOnlyList<MigrationRecord> members,
            MatchGroupKind kind,
            string? survivorId,
            MatchGroupScore score,
            IReadOnlyList<FieldContribution> topContributions,
            IReadOnlyList<EntityDecision> decisions)
        {
            ValidateGroupId(groupId);
            ValidateKind(kind);
            ValidateMembers(members);
            ValidateContributions(topContributions);
            ValidateDecisions(decisions);

            GroupId = groupId;
            Members = CopyMembers(members);
            Kind = kind;
            SurvivorId = survivorId;
            _score = score;
            Comparisons = score.Comparisons;
            TopContributions = topContributions;
            Decisions = decisions;
            NeedsReview = ComputeNeedsReview(kind, survivorId, decisions);
        }

        /// <summary>Gets the best fuzzy score in the group, or null when there is no fuzzy score.</summary>
        public double? BestScore => _score.BestScore;

        /// <summary>Gets the number of candidate comparisons performed to form this group.</summary>
        public int Comparisons { get; }

        /// <summary>Gets the reviewer decisions applied to this group.</summary>
        public IReadOnlyList<EntityDecision> Decisions { get; }

        /// <summary>Gets the stable non-empty group id.</summary>
        public string GroupId { get; }

        /// <summary>Gets whether the group stopped at a configured bound and needs review.</summary>
        public bool IsIncomplete => Kind == MatchGroupKind.Incomplete;

        /// <summary>Gets the group kind.</summary>
        public MatchGroupKind Kind { get; }

        /// <summary>Gets the matched records in stable source order.</summary>
        public IReadOnlyList<MigrationRecord> Members { get; }

        /// <summary>Gets whether this group needs a reviewer decision before any survivor is chosen.</summary>
        public bool NeedsReview { get; }

        /// <summary>Gets the chosen survivor source id, or null when a reviewer must decide.</summary>
        public string? SurvivorId { get; }

        /// <summary>Gets the field contributions that drove the best score.</summary>
        public IReadOnlyList<FieldContribution> TopContributions { get; }

        internal static void ValidateGroupId(string groupId)
        {
            if (object.ReferenceEquals(groupId, null))
            {
                throw new ArgumentNullException(nameof(groupId));
            }

            if (string.IsNullOrWhiteSpace(groupId))
            {
                throw new ArgumentException("The group id must not be empty or white space, but it is '" + groupId + "'.", nameof(groupId));
            }
        }

        private static bool ComputeNeedsReview(MatchGroupKind kind, string? survivorId, IReadOnlyList<EntityDecision> decisions)
        {
            if (kind == MatchGroupKind.Ambiguous || kind == MatchGroupKind.Manual || kind == MatchGroupKind.Incomplete)
            {
                return true;
            }

            if (decisions.Count > 0)
            {
                ReviewDecision lastDecision = decisions[decisions.Count - 1].Decision;
                if (lastDecision == ReviewDecision.Defer || lastDecision == ReviewDecision.Ambiguous)
                {
                    return true;
                }
            }

            return (kind == MatchGroupKind.Exact || kind == MatchGroupKind.Fuzzy) && object.ReferenceEquals(survivorId, null);
        }

        private static List<MigrationRecord> CopyMembers(IReadOnlyList<MigrationRecord> members)
        {
            List<MigrationRecord> copy = new List<MigrationRecord>(members.Count);
            foreach (MigrationRecord member in members)
            {
                if (object.ReferenceEquals(member, null))
                {
                    throw new ArgumentNullException(nameof(members), "The members list holds a null record.");
                }

                copy.Add(member);
            }

            return copy;
        }

        private static void ValidateContributions(IReadOnlyList<FieldContribution> topContributions)
        {
            if (object.ReferenceEquals(topContributions, null))
            {
                throw new ArgumentNullException(nameof(topContributions));
            }

            if (topContributions.Any(contribution => object.ReferenceEquals(contribution, null)))
            {
                throw new ArgumentNullException(nameof(topContributions), "The contributions list holds a null entry.");
            }
        }

        private static void ValidateDecisions(IReadOnlyList<EntityDecision> decisions)
        {
            if (object.ReferenceEquals(decisions, null))
            {
                throw new ArgumentNullException(nameof(decisions));
            }

            if (decisions.Any(decision => object.ReferenceEquals(decision, null)))
            {
                throw new ArgumentNullException(nameof(decisions), "The decisions list holds a null entry.");
            }
        }

        private static void ValidateKind(MatchGroupKind kind)
        {
            if (kind == MatchGroupKind.Unknown)
            {
                throw new ArgumentException("The group kind must be specified.", nameof(kind));
            }
        }

        private static void ValidateMembers(IReadOnlyList<MigrationRecord> members)
        {
            if (object.ReferenceEquals(members, null))
            {
                throw new ArgumentNullException(nameof(members));
            }
        }

        /// <summary>
        /// The score and comparison total carried by a match group.
        /// </summary>
        public struct MatchGroupScore
        {
            /// <summary>Creates a match group score.</summary>
            public MatchGroupScore(double? bestScore, int comparisons)
            {
                BestScore = bestScore;
                Comparisons = comparisons;
            }

            /// <summary>Gets the best fuzzy score in the group, or null when there is no fuzzy score.</summary>
            public double? BestScore { get; }

            /// <summary>Gets the number of candidate comparisons performed to form this group.</summary>
            public int Comparisons { get; }
        }
    }
}
