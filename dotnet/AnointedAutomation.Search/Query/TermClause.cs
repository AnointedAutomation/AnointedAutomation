// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from Apache Lucene lucene/core/src/java/org/apache/lucene/search/ (BooleanClause.Occur, TermQuery,
// PhraseQuery, FuzzyQuery) and tantivy src/query/ (Occur, TermQuery, PhraseQuery, FuzzyTermQuery).
// Translated from Java and Rust to C# as a small typed query model.

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Search.Query
{

    /// <summary>Every analyzed word of <see cref="Text"/> must match (a BooleanQuery of MUST TermQuery).</summary>
    public sealed class TermClause : QueryClause
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="TermClause"/> class.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <param name="occur">The occur.</param>
        /// <param name="fields">The fields.</param>
        public TermClause(string text, Occur occur, IReadOnlyList<string>? fields)
            : base(occur, fields)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("Text is required.", nameof(text));
            }
            Text = text;
        }

        /// <summary>The term text to match.</summary>
        public string Text { get; }
    }
}
