// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from tantivy levenshtein_automata src/lib.rs (LevenshteinAutomatonBuilder) by Paul Masurel (MIT),
// with the caching role of Apache Lucene lucene/core/src/java/org/apache/lucene/util/automaton/LevenshteinAutomata.java
// (one parametric description per distance and transposition setting). Translated from Rust and Java to C#.

using System;
using System.Collections.Concurrent;

namespace AnointedAutomation.Search.Fuzzy
{
    /// <summary>Builds Levenshtein DFAs for queries. The parametric DFA is computed once per
    /// (maxDistance, transposition) and cached process wide.</summary>
    public sealed class LevenshteinAutomatonBuilder
    {
        /// <summary>Lucene's LevenshteinAutomata.MAXIMUM_SUPPORTED_DISTANCE.</summary>
        public const int MaximumSupportedDistance = 2;

        private static readonly ConcurrentDictionary<int, ParametricDfa> Cache = new ConcurrentDictionary<int, ParametricDfa>();

        private readonly ParametricDfa _parametric;

        /// <summary>Creates a builder of Levenshtein automata for one maximum edit distance.</summary>
        /// <param name="maxDistance">0 to 2 edits.</param>
        /// <param name="transposition">An adjacent swap costs one edit (Damerau), not two.</param>
        public LevenshteinAutomatonBuilder(int maxDistance, bool transposition)
        {
            if (maxDistance < 0 || maxDistance > MaximumSupportedDistance)
            {
                throw new ArgumentOutOfRangeException(nameof(maxDistance), "Supported distances are 0 to " + MaximumSupportedDistance + ".");
            }
            MaxDistance = maxDistance;
            Transposition = transposition;
            int key = maxDistance * 2 + (transposition ? 1 : 0);
            _parametric = Cache.GetOrAdd(key, _ => ParametricDfa.FromNfa(new LevenshteinNfa(maxDistance, transposition)));
        }

        /// <summary>The largest edit distance the automaton recognises.</summary>
        public int MaxDistance { get; }

        /// <summary>Whether swapping two adjacent characters counts as one edit.</summary>
        public bool Transposition { get; }

        /// <summary>DFA matching strings within MaxDistance of <paramref name="query"/>.</summary>
        /// <param name="query">The string to match against.</param>
        /// <returns>The automaton for the query.</returns>
        public LevenshteinDfa BuildDfa(string query)
        {
            if (query == null)
            {
                throw new ArgumentNullException(nameof(query));
            }
            return _parametric.BuildDfa(query, false);
        }

        /// <summary>DFA matching strings that START with something within MaxDistance of <paramref name="query"/>.</summary>
        /// <param name="query">The string to match against.</param>
        /// <returns>The prefix automaton for the query.</returns>
        public LevenshteinDfa BuildPrefixDfa(string query)
        {
            if (query == null)
            {
                throw new ArgumentNullException(nameof(query));
            }
            return _parametric.BuildDfa(query, true);
        }
    }
}
