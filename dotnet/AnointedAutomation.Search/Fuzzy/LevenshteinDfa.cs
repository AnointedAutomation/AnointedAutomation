// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from tantivy levenshtein_automata src/dfa.rs by Paul Masurel (MIT). Translated from Rust to C#:
// transitions are per char (UTF-16) instead of per UTF-8 byte; state 0 is the sink, as in dfa.rs.

using System.Collections.Generic;

namespace AnointedAutomation.Search.Fuzzy
{
    /// <summary>A deterministic automaton that reads a string and reports its edit distance to the query.</summary>
    public sealed class LevenshteinDfa
    {
        /// <summary>The dead state: no continuation can come back within the maximum distance.</summary>
        public const int SinkState = 0;

        private readonly int[] _defaults;
        private readonly LevenshteinDistance[] _distances;
        private readonly Dictionary<char, int>?[] _transitions;

        /// <summary>Creates an automaton from precomputed tables.</summary>
        /// <param name="defaults">The next state of each state for characters without their own transition.</param>
        /// <param name="transitions">The per state transitions keyed by character, or <c>null</c> where a state has none.</param>
        /// <param name="distances">The edit distance reported by each state.</param>
        /// <param name="initialState">The state evaluation starts in.</param>
        internal LevenshteinDfa(int[] defaults, Dictionary<char, int>?[] transitions, LevenshteinDistance[] distances, int initialState)
        {
            _defaults = defaults;
            _transitions = transitions;
            _distances = distances;
            InitialState = initialState;
        }

        /// <summary>The state the automaton starts in.</summary>
        public int InitialState { get; }

        /// <summary>The number of states in the automaton.</summary>
        public int StateCount => _defaults.Length;

        /// <summary>
        /// Gets the edit distance a state stands for.
        /// </summary>
        /// <param name="state">The state to look up.</param>
        /// <returns>The distance at that state.</returns>
        public LevenshteinDistance Distance(int state) => _distances[state];

        /// <summary>Runs the whole string from the initial state.</summary>
        /// <param name="text">The string to run through the automaton.</param>
        /// <returns>The edit distance of the state reached after reading the whole text.</returns>
        public LevenshteinDistance Eval(string text)
        {
            int state = InitialState;
            foreach (char c in text)
            {
                state = Transition(state, c);
            }
            return Distance(state);
        }

        /// <summary>
        /// Gets the state reached from a state on one input character.
        /// </summary>
        /// <param name="state">The current state.</param>
        /// <param name="c">The next input character.</param>
        /// <returns>The next state.</returns>
        public int Transition(int state, char c)
        {
            Dictionary<char, int>? map = _transitions[state];
            int next;
            if (map != null && map.TryGetValue(c, out next))
            {
                return next;
            }
            return _defaults[state];
        }
    }
}
