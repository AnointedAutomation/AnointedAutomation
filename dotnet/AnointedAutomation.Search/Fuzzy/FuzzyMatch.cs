// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from Apache Lucene lucene/core/src/java/org/apache/lucene/search/FuzzyTermsEnum.java (prefix
// length, max edits, transpositions) and tantivy src/query/fuzzy_query.rs with src/query/automaton_weight.rs
// (running a Levenshtein DFA over the term dictionary). Translated from Java and Rust to C#: the FST walk
// became a walk over a sorted term array that reuses DFA states across the shared prefix of neighbors.

using System;
using System.Collections.Generic;
using AnointedAutomation.Search.Index;

namespace AnointedAutomation.Search.Fuzzy
{
    /// <summary>One dictionary term within the edit budget of a fuzzy query.</summary>
    public readonly struct FuzzyMatch
    {
        private readonly string _term;

        /// <summary>
        /// Initializes a new instance of the <see cref="FuzzyMatch"/> class.
        /// </summary>
        /// <param name="term">The term.</param>
        /// <param name="distance">The distance.</param>
        public FuzzyMatch(string term, int distance)
        {
            _term = term;
            Distance = distance;
        }

        /// <summary>The edit distance between the query term and the match.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int Distance { get; }

        /// <summary>The matching dictionary term.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Term => _term;
    }
}
