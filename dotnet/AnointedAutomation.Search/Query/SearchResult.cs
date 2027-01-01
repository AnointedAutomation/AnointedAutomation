// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// The result side of the query API, after tantivy src/collector/top_score_collector.rs (scored doc
// addresses) and Apache Lucene TopDocs/ScoreDoc. Translated from Rust and Java concepts to C#.

using System.Collections.Generic;

namespace AnointedAutomation.Search.Query
{
    /// <summary>One ranked document (Lucene ScoreDoc).</summary>
    /// <typeparam name="TDocument">The type of the indexed documents.</typeparam>
    public sealed class SearchHit<TDocument>
    {
        /// <summary>The document's position in the indexed list.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int DocId { get; init; }

        /// <summary>The matching document.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public required TDocument Document { get; init; }

        /// <summary>The relevance score of the match.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public decimal Score { get; init; }
    }

    /// <summary>A page of ranked documents (Lucene TopDocs).</summary>
    /// <typeparam name="TDocument">The type of the indexed documents.</typeparam>
    public sealed class SearchResult<TDocument>
    {
        /// <summary>The matching hits, best first.</summary>
        public required List<SearchHit<TDocument>> Hits { get; init; }

        /// <summary>All matching documents before limit and offset.</summary>
        public int TotalHits { get; init; }
    }
}
