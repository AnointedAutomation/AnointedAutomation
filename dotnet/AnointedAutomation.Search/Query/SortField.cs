// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from tantivy src/query/range_query/ (fast field range filtering) and Apache Lucene
// lucene/core/src/java/org/apache/lucene/document/LongPoint.java newRangeQuery / TermInSetQuery semantics.
// Translated from Rust and Java to C#.

using System;
using System.Collections.Generic;
using AnointedAutomation.Search.Index;

namespace AnointedAutomation.Search.Query
{

    /// <summary>Sort by a fast field. Documents without a value sort last either way.</summary>
    public sealed class SortField
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SortField"/> class.
        /// </summary>
        /// <param name="field">The field.</param>
        /// <param name="descending">The descending.</param>
        public SortField(string field, bool descending)
        {
            if (string.IsNullOrWhiteSpace(field))
            {
                throw new ArgumentException("Field is required.", nameof(field));
            }
            Field = field;
            Descending = descending;
        }

        /// <summary>Whether to sort from the largest value to the smallest.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool Descending { get; }
        /// <summary>The fast field to sort by.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Field { get; }
    }
}
