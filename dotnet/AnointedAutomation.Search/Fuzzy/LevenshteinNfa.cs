// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from tantivy levenshtein_automata src/levenshtein_nfa.rs and src/index.rs by Paul Masurel (MIT),
// itself based on "Fast String Correction with Levenshtein-Automata" (Schulz and Mihov, 2002), the same
// paper behind Apache Lucene's LevenshteinAutomata.java. Translated from Rust to C#.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace AnointedAutomation.Search.Fuzzy
{

    /// <summary>The (Damerau) Levenshtein NFA, simulated over characteristic vectors.</summary>
    internal sealed class LevenshteinNfa
    {
        public LevenshteinNfa(int maxDistance, bool transposition)
        {
            MaxDistance = maxDistance;
            Damerau = transposition;
        }

        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool Damerau { get; }

        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int MaxDistance { get; }

        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int MultistateDiameter => 2 * MaxDistance + 1;

        /// <summary>Distance by direct NFA simulation (reference implementation for tests).</summary>
        public LevenshteinDistance ComputeDistance(string query, string other)
        {
            MultiState current = InitialStates();
            MultiState next = new MultiState();
            foreach (char c in other)
            {
                ulong chi = 0;
                for (int i = 0; i < query.Length && i < 64; i++)
                {
                    if (query[i] == c) { chi |= 1UL << i; }
                }
                Transition(current, next, chi);
                MultiState swap = current;
                current = next;
                next = swap;
            }
            return MultistateDistance(current, query.Length);
        }

        public static MultiState InitialStates()
        {
            MultiState ms = new MultiState();
            ms.AddState(new NfaState(0, 0, false));
            return ms;
        }

        public LevenshteinDistance MultistateDistance(MultiState multistate, int queryLen)
        {
            int best = int.MaxValue;
            foreach (NfaState s in multistate.States)
            {
                int d = s.Distance + Math.Abs(queryLen - s.Offset);
                if (d <= MaxDistance && d < best)
                {
                    best = d;
                }
            }
            return best == int.MaxValue ? LevenshteinDistance.AtLeast(MaxDistance + 1) : LevenshteinDistance.Exact(best);
        }

        public void Transition(MultiState current, MultiState dest, ulong shiftedChiVector)
        {
            dest.Clear();
            ulong mask = (1UL << MultistateDiameter) - 1UL;
            foreach (NfaState state in current.States)
            {
                ulong shifted = (shiftedChiVector >> state.Offset) & mask;
                SimpleTransition(state, shifted, dest);
            }
            dest.SortStates();
        }

        private static bool ExtractBit(ulong bitset, int pos) => ((bitset >> pos) & 1UL) == 1UL;

        private void SimpleTransition(NfaState state, ulong symbol, MultiState multistate)
        {
            if (state.Distance < MaxDistance)
            {
                // insertion
                multistate.AddState(new NfaState(state.Offset, state.Distance + 1, false));
                // substitution
                multistate.AddState(new NfaState(state.Offset + 1, state.Distance + 1, false));
                // deletions
                for (int d = 1; d < MaxDistance + 1 - state.Distance; d++)
                {
                    if (ExtractBit(symbol, d))
                    {
                        multistate.AddState(new NfaState(state.Offset + 1 + d, state.Distance + d, false));
                    }
                }
                // transposition
                if (Damerau && ExtractBit(symbol, 1))
                {
                    multistate.AddState(new NfaState(state.Offset, state.Distance + 1, true));
                }
            }
            if (ExtractBit(symbol, 0))
            {
                multistate.AddState(new NfaState(state.Offset + 1, state.Distance, false));
            }
            if (state.InTranspose && ExtractBit(symbol, 0))
            {
                multistate.AddState(new NfaState(state.Offset + 2, state.Distance, false));
            }
        }
    }
}
