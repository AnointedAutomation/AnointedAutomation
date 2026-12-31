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
    /// <summary>One NFA state: how far into the query, how many edits so far, and whether a transposition is open.</summary>
    internal readonly struct NfaState
    {
        /// <summary>Creates an NFA state.</summary>
        /// <param name="offset">The number of query characters consumed.</param>
        /// <param name="distance">The number of edits used.</param>
        /// <param name="inTranspose">Whether a transposition has been started and not yet completed.</param>
        public NfaState(int offset, int distance, bool inTranspose)
        {
            Offset = offset;
            Distance = distance;
            InTranspose = inTranspose;
        }

        /// <summary>The number of edits used to reach this state.</summary>
        public int Distance { get; }
        /// <summary>Whether a transposition is open.</summary>
        public bool InTranspose { get; }
        /// <summary>The number of query characters consumed.</summary>
        public int Offset { get; }

        /// <summary>True when this state makes <paramref name="other"/> redundant.</summary>
        /// <param name="other">The state to compare with.</param>
        /// <returns><c>true</c> if <paramref name="other"/> can be dropped.</returns>
        public bool Imply(NfaState other)
        {
            bool transposeImply = InTranspose || !other.InTranspose;
            int deltaOffset = Math.Abs(Offset - other.Offset);
            if (transposeImply)
            {
                return other.Distance >= Distance + deltaOffset;
            }
            return other.Distance > Distance + deltaOffset;
        }
    }

    /// <summary>A set of NFA states with redundant states pruned.</summary>
    internal sealed class MultiState
    {
        public readonly List<NfaState> States = new List<NfaState>();

        /// <summary>Adds a state unless an existing one makes it redundant, removing any states it makes redundant.</summary>
        /// <param name="newState">The state to add.</param>
        public void AddState(NfaState newState)
        {
            if (States.Any(s => s.Imply(newState)))
            {
                return;
            }
            int i = 0;
            while (i < States.Count)
            {
                if (newState.Imply(States[i]))
                {
                    // swap_remove
                    States[i] = States[States.Count - 1];
                    States.RemoveAt(States.Count - 1);
                }
                else
                {
                    i++;
                }
            }
            States.Add(newState);
        }

        /// <summary>Removes every state from the set.</summary>
        public void Clear() => States.Clear();

        /// <summary>Copies the set.</summary>
        /// <returns>A new set holding the same states.</returns>
        public MultiState Clone()
        {
            MultiState copy = new MultiState();
            copy.States.AddRange(States);
            return copy;
        }

        /// <summary>Identity key for the shape index.</summary>
        /// <returns>A string listing each state in order.</returns>
        public string Key()
        {
            StringBuilder sb = new StringBuilder(States.Count * 6);
            foreach (NfaState s in States)
            {
                sb.Append(s.Offset).Append(',').Append(s.Distance).Append(s.InTranspose ? 't' : 'f').Append(';');
            }
            return sb.ToString();
        }

        /// <summary>Shifts offsets so the smallest is 0; returns the shift.</summary>
        /// <returns>The amount subtracted from every offset.</returns>
        public int Normalize()
        {
            int min = States.Count == 0 ? 0 : States.Min(state => state.Offset);
            for (int i = 0; i < States.Count; i++)
            {
                NfaState s = States[i];
                States[i] = new NfaState(s.Offset - min, s.Distance, s.InTranspose);
            }
            SortStates();
            return min;
        }

        /// <summary>Orders the states by offset, then distance, then transposition flag.</summary>
        public void SortStates()
        {
            States.Sort(static (left, right) =>
                (left.Offset, left.Distance, left.InTranspose).CompareTo(
                    (right.Offset, right.Distance, right.InTranspose)));
        }
    }

    /// <summary>The (Damerau) Levenshtein NFA, simulated over characteristic vectors.</summary>
    internal sealed class LevenshteinNfa
    {
        /// <summary>Creates the automaton for one maximum edit distance.</summary>
        /// <param name="maxDistance">The largest number of edits accepted.</param>
        /// <param name="transposition">Whether swapping two adjacent characters counts as one edit.</param>
        public LevenshteinNfa(int maxDistance, bool transposition)
        {
            MaxDistance = maxDistance;
            Damerau = transposition;
        }

        /// <summary>Whether an adjacent swap counts as one edit.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool Damerau { get; }

        /// <summary>The largest number of edits accepted.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int MaxDistance { get; }

        /// <summary>The width of the window of query positions a set of states can cover.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int MultistateDiameter => 2 * MaxDistance + 1;

        /// <summary>Distance by direct NFA simulation (reference implementation for tests).</summary>
        /// <param name="query">The query string; only its first 64 characters are compared.</param>
        /// <param name="other">The string to measure against the query.</param>
        /// <returns>The exact distance, or a lower bound when it exceeds the maximum.</returns>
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

        /// <summary>Creates the state set the simulation starts from.</summary>
        /// <returns>A set holding the single state at offset 0 with no edits.</returns>
        public static MultiState InitialStates()
        {
            MultiState ms = new MultiState();
            ms.AddState(new NfaState(0, 0, false));
            return ms;
        }

        /// <summary>Gets the edit distance a set of states reports once the input has ended.</summary>
        /// <param name="multistate">The states reached.</param>
        /// <param name="queryLen">The length of the query, relative to the same offset origin as the states.</param>
        /// <returns>The smallest distance over the states, or a lower bound when none is within the maximum.</returns>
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

        /// <summary>Computes the states reached after reading one input character.</summary>
        /// <param name="current">The states before the character.</param>
        /// <param name="dest">The set that is cleared and filled with the states after it.</param>
        /// <param name="shiftedChiVector">A bit per query position, set where the query holds the input character.</param>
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

        /// <summary>Reads one bit of a bit vector.</summary>
        /// <param name="bitset">The bit vector.</param>
        /// <param name="pos">The bit position.</param>
        /// <returns><c>true</c> if the bit is set.</returns>
        private static bool ExtractBit(ulong bitset, int pos) => ((bitset >> pos) & 1UL) == 1UL;

        /// <summary>Adds the successors of one state: insertion, substitution, deletions, transposition and match.</summary>
        /// <param name="state">The state to expand.</param>
        /// <param name="symbol">The characteristic bits of the input character, shifted to the offset of the state.</param>
        /// <param name="multistate">The set the successors are added to.</param>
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
