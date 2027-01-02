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
            int min = States.Count == 0 ? 0 : States.Min(state => state.Offset);
            for (int i = 0; i < States.Count; i++)
            {
                NfaState s = States[i];
                States[i] = new NfaState(s.Offset - min, s.Distance, s.InTranspose);
            }
            SortStates();
            return min;
        }

        public void SortStates()
        {
            States.Sort(static (left, right) =>
                (left.Offset, left.Distance, left.InTranspose).CompareTo(
                    (right.Offset, right.Distance, right.InTranspose)));
        }
    }
}
