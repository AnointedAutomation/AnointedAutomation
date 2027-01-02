// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from Apache Lucene lucene/core/src/java/org/apache/lucene/search/ (BooleanClause.Occur, TermQuery,
// PhraseQuery, FuzzyQuery) and tantivy src/query/ (Occur, TermQuery, PhraseQuery, FuzzyTermQuery).
// Translated from Java and Rust to C# as a small typed query model.

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Search.Query
{

    /// <summary>The analyzed words of <see cref="Text"/> in order, each within <see cref="Slop"/> extra
    /// positions of the previous, in one positions enabled field.</summary>
    public sealed class PhraseClause : QueryClause
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PhraseClause"/> class.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <param name="slop">The slop.</param>
        /// <param name="occur">The occur.</param>
        /// <param name="fields">The fields.</param>
        public PhraseClause(string text, int slop, Occur occur, IReadOnlyList<string>? fields)
            : base(occur, fields)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("Text is required.", nameof(text));
            }
            if (slop < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(slop));
            }
            Text = text;
            Slop = slop;
        }

        /// <summary>How many positions the phrase terms may be apart.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        public int Slop { get; }
        /// <summary>The phrase text to match.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        public string Text { get; }
    }
}
