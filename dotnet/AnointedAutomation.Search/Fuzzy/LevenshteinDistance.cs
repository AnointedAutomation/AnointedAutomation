// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from tantivy levenshtein_automata src/levenshtein_nfa.rs (Distance) by Paul Masurel (MIT).
// Translated from Rust to C#.

namespace AnointedAutomation.Search.Fuzzy
{
    /// <summary>An edit distance: exact, or "at least" when it exceeds the automaton's maximum.</summary>
    public readonly struct LevenshteinDistance
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="LevenshteinDistance"/> class.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <param name="isExact">The is exact.</param>
        public LevenshteinDistance(int value, bool isExact)
        {
            Value = value;
            IsExact = isExact;
        }

        /// <summary>The edit distance, or its lower bound when it is not exact.</summary>
        public int Value { get; }

        /// <summary>True when <see cref="Value"/> is the exact distance (within the maximum).</summary>
        public bool IsExact { get; }

        /// <summary>
        /// Creates an exact distance.
        /// </summary>
        /// <param name="value">The exact edit distance.</param>
        /// <returns>A distance flagged exact.</returns>
        public static LevenshteinDistance Exact(int value) => new LevenshteinDistance(value, true);

        /// <summary>
        /// Creates a lower-bound distance, used when the true distance exceeds the automaton maximum.
        /// </summary>
        /// <param name="value">The smallest possible edit distance.</param>
        /// <returns>A distance flagged as a lower bound.</returns>
        public static LevenshteinDistance AtLeast(int value) => new LevenshteinDistance(value, false);

        /// <inheritdoc/>
        public override string ToString() => (IsExact ? "Exact(" : "AtLeast(") + Value + ")";
    }
}
