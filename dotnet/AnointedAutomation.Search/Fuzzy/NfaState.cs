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
        public NfaState(int offset, int distance, bool inTranspose)
        {
            Offset = offset;
            Distance = distance;
            InTranspose = inTranspose;
        }

        public int Distance { get; }
        public bool InTranspose { get; }
        public int Offset { get; }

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
    }
}
