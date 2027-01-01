// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// The request side of the query API. Shaped after Apache Lucene IndexSearcher.search(Query, n, Sort) with a
// BooleanQuery of clauses, and tantivy's TopDocs collector (limit, offset, order by fast field). Translated
// from Java and Rust concepts to C#.

using System;
using System.Collections.Generic;
using AnointedAutomation.Search.Index;

namespace AnointedAutomation.Search.Query
{
    /// <summary>One search: a boolean combination of <see cref="Clauses"/>, optional fast field filters and
    /// sorts. <see cref="Limit"/> is required.</summary>
    /// <typeparam name="TDocument">The type of the indexed documents.</typeparam>
    public sealed class SearchRequest<TDocument>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SearchRequest{TDocument}"/> class.
        /// </summary>
        /// <param name="limit">The limit.</param>
        /// <param name="offset">The offset.</param>
        public SearchRequest(int limit, int offset)
        {
            if (limit < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(limit), "Limit must be at least 1.");
            }
            if (offset < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(offset));
            }
            Limit = limit;
            Offset = offset;
        }

        /// <summary>The clauses of the boolean query (Lucene BooleanClause list).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public List<QueryClause> Clauses { get; } = new List<QueryClause>();

        /// <summary>Fast field filters (all must pass; Lucene FILTER clauses).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public List<FastFieldFilter> Filters { get; } = new List<FastFieldFilter>();

        /// <summary>The maximum number of hits to return.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int Limit { get; }

        /// <summary>The number of leading hits to skip.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int Offset { get; }

        /// <summary>When non empty, results order by these fields, then score, instead of score (Lucene Sort).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public List<SortField> Sort { get; } = new List<SortField>();

        /// <summary>Applies every filter of a request to every document.</summary>
        /// <param name="snapshot">The snapshot being searched.</param>
        /// <param name="request">The request holding the filters.</param>
        /// <returns>Which document ids pass all filters, or <c>null</c> when the request has no filters.</returns>
        internal static bool[]? BuildAllowed(IndexSnapshot<TDocument> snapshot, SearchRequest<TDocument> request)
        {
            if (request.Filters.Count == 0)
            {
                return null;
            }
            List<Func<int, bool>> tests = new List<Func<int, bool>>();
            foreach (FastFieldFilter filter in request.Filters)
            {
                if (filter == null)
                {
                    throw new ArgumentException("A filter is null.", nameof(request));
                }
                tests.Add(filter.Compile(snapshot.Column(filter.Field)));
            }
            int n = snapshot.Documents.Count;
            bool[] allowed = new bool[n];
            for (int doc = 0; doc < n; doc++)
            {
                bool ok = true;
                for (int t = 0; t < tests.Count && ok; t++)
                {
                    ok = tests[t](doc);
                }
                allowed[doc] = ok;
            }
            return allowed;
        }
    }
}
