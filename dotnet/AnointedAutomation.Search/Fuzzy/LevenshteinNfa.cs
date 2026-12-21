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
    internal readonly struct NfaState : IComparable<NfaState>
    {
        public NfaState(int offset, int distance, bool inTranspose)
        {
            Offset = offset;
            Distance = distance;
            InTranspose = inTranspose;
        }

        public int Distance { get; }
        public bool InTranspose { get; }
        public int Offset { get; }

        public int CompareTo(NfaState other)
        {
            int c = Distance.CompareTo(other.Distance);
            if (c != 0) { return c; }
            c = InTranspose.CompareTo(other.InTranspose);
            if (c != 0) { return c; }
            return Offset.CompareTo(other.Offset);
        }

        public override bool Equals(object? obj) => obj is NfaState other && CompareTo(other) == 0;
        public override int GetHashCode() => HashCode.Combine(Offset, Distance, InTranspose);

        /// <summary>True when this state makes <paramref name="other"/> redundant.</summary>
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

        public static bool operator ==(NfaState left, NfaState right) => left.Equals(right);
        public static bool operator !=(NfaState left, NfaState right) => !left.Equals(right);
        public static bool operator <(NfaState left, NfaState right) => left.CompareTo(right) < 0;
        public static bool operator <=(NfaState left, NfaState right) => left.CompareTo(right) <= 0;
        public static bool operator >(NfaState left, NfaState right) => left.CompareTo(right) > 0;
        public static bool operator >=(NfaState left, NfaState right) => left.CompareTo(right) >= 0;
    }

    /// <summary>A set of NFA states with redundant states pruned.</summary>
    internal sealed class MultiState
    {
        public readonly List<NfaState> States = new List<NfaState>();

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

        public void Clear() => States.Clear();

        public MultiState Clone()
        {
            MultiState copy = new MultiState();
            copy.States.AddRange(States);
            return copy;
        }

        /// <summary>Identity key for the shape index.</summary>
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
        public int Normalize()
        {
            if (States.Count == 0) return 0;
            int min = States.Min(s => s.Offset);
            var newStates = States.Select(s => new NfaState(s.Offset - min, s.Distance, s.InTranspose)).ToList();
            States.Clear();
            States.AddRange(newStates);
            States.Sort();
            return min;
        }
    }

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
            dest.States.Sort();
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
