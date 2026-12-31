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
    /// <summary>A filter over one fast field. Documents without a value fail range and AnyKeyword filters and pass NoKeyword.</summary>
    public sealed class FastFieldFilter
    {
        /// <summary>Creates a range or keyword filter.</summary>
        /// <param name="field">The fast field name.</param>
        /// <param name="min">The inclusive lower bound, or <c>null</c> for none.</param>
        /// <param name="max">The inclusive upper bound, or <c>null</c> for none.</param>
        /// <param name="keywords">The keywords to test for, or <c>null</c> for a range filter.</param>
        /// <param name="exclude">Whether documents with any of the keywords are rejected.</param>
        private FastFieldFilter(string field, decimal? min, decimal? max, IReadOnlyList<string>? keywords, bool exclude)
        {
            if (string.IsNullOrWhiteSpace(field))
            {
                throw new ArgumentException("Field is required.", nameof(field));
            }
            Field = field;
            Min = min;
            Max = max;
            Keywords = keywords;
            Exclude = exclude;
        }

        /// <summary>For keyword filters: reject documents having any of the keywords instead.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool Exclude { get; }

        /// <summary>The fast field the filter reads.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Field { get; }

        /// <summary>For keyword filters: the accepted keywords (any of).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyList<string>? Keywords { get; }

        /// <summary>Inclusive upper bound; null for an open range.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public decimal? Max { get; }

        /// <summary>Inclusive lower bound; null for an open range.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public decimal? Min { get; }

        /// <summary>Documents having any of <paramref name="keywords"/> in a keyword field.</summary>
        /// <param name="field">The keyword field name.</param>
        /// <param name="keywords">The keywords a document must have at least one of.</param>
        /// <returns>The filter.</returns>
        public static FastFieldFilter AnyKeyword(string field, IReadOnlyList<string> keywords)
        {
            if (keywords == null || keywords.Count == 0)
            {
                throw new ArgumentException("At least one keyword is required.", nameof(keywords));
            }
            return new FastFieldFilter(field, null, null, keywords, false);
        }

        /// <summary>
        /// Creates a filter matching documents whose field equals a value.
        /// </summary>
        /// <param name="field">The fast field name.</param>
        /// <param name="value">The value to match.</param>
        /// <returns>The filter.</returns>
        public static FastFieldFilter Equal(string field, decimal value) => new FastFieldFilter(field, value, value, null, false);

        /// <summary>Documents having none of <paramref name="keywords"/> in a keyword field.</summary>
        /// <param name="field">The keyword field name.</param>
        /// <param name="keywords">The keywords a document must have none of.</param>
        /// <returns>The filter.</returns>
        public static FastFieldFilter NoKeyword(string field, IReadOnlyList<string> keywords)
        {
            if (keywords == null || keywords.Count == 0)
            {
                throw new ArgumentException("At least one keyword is required.", nameof(keywords));
            }
            return new FastFieldFilter(field, null, null, keywords, true);
        }

        /// <summary>min &lt;= value &lt;= max on an integer or decimal field; at least one bound required.</summary>
        /// <param name="field">The numeric field name.</param>
        /// <param name="min">The inclusive lower bound, or <c>null</c> for none.</param>
        /// <param name="max">The inclusive upper bound, or <c>null</c> for none.</param>
        /// <returns>The filter.</returns>
        public static FastFieldFilter Range(string field, decimal? min, decimal? max)
        {
            if (!min.HasValue && !max.HasValue)
            {
                throw new ArgumentException("A range needs at least one bound.");
            }
            if (min.HasValue && max.HasValue && min.Value > max.Value)
            {
                throw new ArgumentException("Range minimum exceeds maximum.");
            }
            return new FastFieldFilter(field, min, max, null, false);
        }

        /// <summary>Turns the filter into a test over the documents of a column.</summary>
        /// <param name="column">The column of the filtered field.</param>
        /// <returns>A predicate on the document id.</returns>
        internal Func<int, bool> Compile(FastFieldColumn column)
        {
            if (Keywords != null)
            {
                return CompileKeywords(column, Keywords);
            }
            if (column.Kind != FastFieldKind.Integer && column.Kind != FastFieldKind.Decimal)
            {
                throw new InvalidOperationException("Range filter on non numeric field '" + Field + "'.");
            }
            decimal? min = Min;
            decimal? max = Max;
            return doc =>
            {
                if (!column.HasValue(doc))
                {
                    return false;
                }
                decimal v = column.Numeric(doc);
                return (!min.HasValue || v >= min.Value) && (!max.HasValue || v <= max.Value);
            };
        }

        /// <summary>Builds the document test of a keyword filter.</summary>
        /// <param name="column">The keyword column of the filtered field.</param>
        /// <param name="keywords">The keywords of the filter.</param>
        /// <returns>A predicate on the document id.</returns>
        private Func<int, bool> CompileKeywords(FastFieldColumn column, IReadOnlyList<string> keywords)
        {
            if (column.Kind != FastFieldKind.Keyword)
            {
                throw new InvalidOperationException("Keyword filter on non keyword field '" + Field + "'.");
            }
            List<int> ords = new List<int>();
            foreach (string k in keywords)
            {
                int ord = column.Ordinal(k);
                if (ord >= 0)
                {
                    ords.Add(ord);
                }
            }
            int[] wanted = ords.ToArray();
            bool exclude = Exclude;
            return doc =>
            {
                bool any = false;
                for (int i = 0; i < wanted.Length && !any; i++)
                {
                    any = column.HasOrdinal(doc, wanted[i]);
                }
                return exclude ? !any : any;
            };
        }
    }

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
