// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.Reconciliation
{
    /// <summary>
    /// The outcome of a reconciliation. Every record of both sides appears in exactly one place: a matched pair, an
    /// ambiguous set, a conflict or an unmatched id, so nothing is counted twice. Every list is sorted ordinally, so
    /// the same records in a different order produce the same result.
    /// </summary>
    public sealed class ReconciliationResult
    {
        /// <summary>
        /// Creates a result from already categorized and already sorted lists.
        /// </summary>
        /// <param name="matched">The matched pairs, sorted by left id.</param>
        /// <param name="unmatchedLeft">The left ids with no pair, sorted ordinally.</param>
        /// <param name="unmatchedRight">The right ids with no pair, sorted ordinally.</param>
        /// <param name="conflicts">The conflicts, sorted by their ids.</param>
        /// <param name="ambiguous">The ambiguous sets, sorted by their ids.</param>
        /// <param name="totals">The per-currency totals, sorted by currency.</param>
        internal ReconciliationResult(
            IReadOnlyList<MatchedPair> matched,
            IReadOnlyList<string> unmatchedLeft,
            IReadOnlyList<string> unmatchedRight,
            IReadOnlyList<ReconConflict> conflicts,
            IReadOnlyList<AmbiguousSet> ambiguous,
            IReadOnlyList<CurrencyTotals> totals)
        {
            Matched = matched;
            UnmatchedLeft = unmatchedLeft;
            UnmatchedRight = unmatchedRight;
            Conflicts = conflicts;
            Ambiguous = ambiguous;
            Totals = totals;
        }

        /// <summary>Gets the ambiguous sets: connected groups with more than one possible pair, nothing assigned, sorted by their ids.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<AmbiguousSet> Ambiguous { get; }

        /// <summary>Gets the conflicts: one per bucket whose leftover records could pair with none, sorted by their ids.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyList<ReconConflict> Conflicts { get; }

        /// <summary>Gets the matched pairs, sorted by <see cref="MatchedPair.LeftId"/> ordinally.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<MatchedPair> Matched { get; }

        /// <summary>Gets the totals of every currency that appears on either side, sorted by currency ordinally.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public IReadOnlyList<CurrencyTotals> Totals { get; }

        /// <summary>Gets the left ids that reached no right record, sorted ordinally.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<string> UnmatchedLeft { get; }

        /// <summary>Gets the right ids that reached no left record, sorted ordinally.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyList<string> UnmatchedRight { get; }
    }
}
