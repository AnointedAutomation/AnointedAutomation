// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from Apache Lucene lucene/core/src/java/org/apache/lucene/search/ (BooleanClause.Occur, TermQuery,
// PhraseQuery, FuzzyQuery) and tantivy src/query/ (Occur, TermQuery, PhraseQuery, FuzzyTermQuery).
// Translated from Java and Rust to C# as a small typed query model.

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Search.Query
{

    /// <summary>Terms within <see cref="MaxEdits"/> of <see cref="Term"/> (Levenshtein automaton).</summary>
    public sealed class FuzzyClause : QueryClause
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="FuzzyClause"/> class.
        /// </summary>
        /// <param name="term">The term.</param>
        /// <param name="maxEdits">The max edits.</param>
        /// <param name="transpositions">The transpositions.</param>
        /// <param name="prefixLength">The prefix length.</param>
        /// <param name="occur">The occur.</param>
        /// <param name="fields">The fields.</param>
        public FuzzyClause(string term, int maxEdits, bool transpositions, int prefixLength, Occur occur, IReadOnlyList<string>? fields)
            : base(occur, fields)
        {
            if (string.IsNullOrWhiteSpace(term))
            {
                throw new ArgumentException("Term is required.", nameof(term));
            }
            if (maxEdits < 0 || maxEdits > Fuzzy.LevenshteinAutomatonBuilder.MaximumSupportedDistance)
            {
                throw new ArgumentOutOfRangeException(nameof(maxEdits));
            }
            if (prefixLength < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(prefixLength));
            }
            Term = term;
            MaxEdits = maxEdits;
            Transpositions = transpositions;
            PrefixLength = prefixLength;
        }

        /// <summary>The largest edit distance a match may have.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        public int MaxEdits { get; }
        /// <summary>How many leading characters must match exactly.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
        public int PrefixLength { get; }
        /// <summary>The term to match approximately.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        public string Term { get; }
        /// <summary>Whether swapping two adjacent characters counts as one edit.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
        public bool Transpositions { get; }
    }
}
