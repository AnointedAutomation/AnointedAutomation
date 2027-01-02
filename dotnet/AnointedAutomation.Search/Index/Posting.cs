// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from tantivy src/postings/ (postings_writer.rs, recorder.rs: per term doc, term frequency and
// position recording; segment_postings.rs) and src/fieldnorm/ (per document field lengths), and Apache
// Lucene lucene/core/src/java/org/apache/lucene/index/ (FreqProxTermsWriterPerField, per field docFreq
// statistics, Terms). Translated from Rust and Java to C#: one immutable in-memory segment of plain arrays,
// no codecs.

using System;
using System.Collections.Generic;
using AnointedAutomation.Search.Analysis;
using AnointedAutomation.Search.Scoring;

namespace AnointedAutomation.Search.Index
{
    /// <summary>One document's occurrences of one term in one field.</summary>
    public readonly struct Posting
    {
        private readonly int _docId;
        private readonly int _termFreq;

        /// <summary>
        /// Initializes a new instance of the <see cref="Posting"/> class.
        /// </summary>
        /// <param name="docId">The doc ID.</param>
        /// <param name="termFreq">The term freq.</param>
        /// <param name="positions">The positions.</param>
        public Posting(int docId, int termFreq, int[] positions)
        {
            _docId = docId;
            _termFreq = termFreq;
            Positions = positions;
        }

        /// <summary>The id of the document the term occurs in.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int DocId => _docId;

        /// <summary>Sorted positions; empty for fields that do not keep them.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int[] Positions { get; }

        /// <summary>How many times the term occurs in the document.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int TermFreq => _termFreq;
    }
}
