// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from Apache Lucene lucene/core/src/java/org/apache/lucene/search/ (BooleanClause.Occur, TermQuery,
// PhraseQuery, FuzzyQuery) and tantivy src/query/ (Occur, TermQuery, PhraseQuery, FuzzyTermQuery).
// Translated from Java and Rust to C# as a small typed query model.

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Search.Query
{

    /// <summary>A typed query clause.</summary>
    public abstract class QueryClause
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="QueryClause"/> class.
        /// </summary>
        /// <param name="occur">The occur.</param>
        /// <param name="fields">The fields.</param>
        protected QueryClause(Occur occur, IReadOnlyList<string>? fields)
        {
            if (occur == Occur.Unknown)
            {
                throw new ArgumentException("Occur is required.", nameof(occur));
            }
            Occur = occur;
            Fields = fields;
        }

        /// <summary>Text fields to search; null searches every text field.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<string>? Fields { get; }

        /// <summary>How this clause takes part in matching.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public Occur Occur { get; }
    }
}
