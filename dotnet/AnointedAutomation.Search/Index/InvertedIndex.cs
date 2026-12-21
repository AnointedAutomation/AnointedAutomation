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
        /// <summary>
        /// Initializes a new instance of the <see cref="Posting"/> class.
        /// </summary>
        /// <param name="docId">The doc ID.</param>
        /// <param name="termFreq">The term freq.</param>
        /// <param name="positions">The positions.</param>
        public Posting(int docId, int termFreq, int[] positions)
        {
            DocId = docId;
            TermFreq = termFreq;
            Positions = positions;
        }

        /// <summary>The id of the document the term occurs in.</summary>
        public int DocId { get; }
        /// <summary>How many times the term occurs in the document.</summary>
        public int TermFreq { get; }

        /// <summary>Sorted positions; empty for fields that do not keep them.</summary>
        public int[] Positions { get; }
    }

    /// <summary>An immutable in-memory inverted index over a fixed list of text fields. Terms are per field
    /// (Lucene's field + term), with per field document frequencies, lengths and a sorted term dictionary.</summary>
    public sealed class InvertedIndex
    {
        private static readonly Posting[] NoPostings = Array.Empty<Posting>();

        private readonly FieldIndex[] _fields;

        internal InvertedIndex(IReadOnlyList<TextFieldOptions> fields, IReadOnlyList<string> names, IReadOnlyList<List<string>[]> documents, TextAnalyzer analyzer)
        {
            Fields = fields;
            FieldNames = names;
            DocCount = documents.Count;
            _fields = new FieldIndex[fields.Count];
            for (int f = 0; f < fields.Count; f++)
            {
                _fields[f] = BuildField(f, fields[f], documents, analyzer);
            }
        }

        private static FieldIndex BuildField(int fieldIndex, TextFieldOptions options, IReadOnlyList<List<string>[]> documents, TextAnalyzer analyzer)
        {
            Dictionary<string, List<Posting>> building = new Dictionary<string, List<Posting>>(StringComparer.Ordinal);
            int[] lengths = new int[documents.Count];
            for (int d = 0; d < documents.Count; d++)
            {
                int length = ProcessDocument(documents[d][fieldIndex], analyzer, out Dictionary<string, List<int>> occurrences);
                lengths[d] = length;
                foreach (KeyValuePair<string, List<int>> pair in occurrences)
                {
                    pair.Value.Sort();
                    List<Posting>? postings;
                    if (!building.TryGetValue(pair.Key, out postings))
                    {
                        postings = new List<Posting>();
                        building[pair.Key] = postings;
                    }
                    postings.Add(new Posting(d, pair.Value.Count, options.Positions ? pair.Value.ToArray() : Array.Empty<int>()));
                }
            }
            return FinalizeField(building, lengths, documents, options);
        }

        private static int ProcessDocument(List<string> values, TextAnalyzer analyzer, out Dictionary<string, List<int>> occurrences)
        {
            occurrences = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            int length = 0;
            int position = 0;
            foreach (string value in values)
            {
                List<Token> tokens = analyzer.Analyze(value);
                if (tokens.Count == 0)
                {
                    continue;
                }
                int end = 0;
                foreach (Token token in tokens)
                {
                    int p = position + token.Position;
                    end = Math.Max(end, token.Position + token.PositionLength);
                    List<int>? list;
                    if (!occurrences.TryGetValue(token.Term, out list))
                    {
                        list = new List<int>();
                        occurrences[token.Term] = list;
                    }
                    if (!list.Contains(p))
                    {
                        // Several tokens at one position (a token graph) are one occurrence.
                        list.Add(p);
                    }
                }
                length += end;
                position += end + SearchSchema<object>.MultiValuePositionGap;
            }
            return length;
        }

        private static FieldIndex FinalizeField(Dictionary<string, List<Posting>> building, int[] lengths, IReadOnlyList<List<string>[]> documents, TextFieldOptions options)
        {
            Dictionary<string, Posting[]> frozen = new Dictionary<string, Posting[]>(building.Count, StringComparer.Ordinal);
            foreach (KeyValuePair<string, List<Posting>> pair in building)
            {
                frozen[pair.Key] = pair.Value.ToArray();
            }
            long total = 0;
            foreach (int len in lengths)
            {
                total += len;
            }
            decimal average = documents.Count == 0 || total == 0 ? 1m : (decimal)total / documents.Count;
            decimal[] norm = new decimal[documents.Count];
            for (int d = 0; d < documents.Count; d++)
            {
                norm[d] = Bm25.LengthNorm(options.K1, options.B, lengths[d], average);
            }
            return new FieldIndex
            {
                Postings = frozen,
                Terms = new TermDictionary(frozen.Keys),
                Lengths = lengths,
                AverageLength = average,
                Norm = norm,
            };
        }

        /// <summary>The number of documents in the index.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int DocCount { get; }

        /// <summary>The names of the indexed text fields, in field order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<string> FieldNames { get; }

        /// <summary>The options of each indexed text field, in field order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<TextFieldOptions> Fields { get; }

        /// <summary>
        /// Gets the average term count of a text field across all documents.
        /// </summary>
        /// <param name="field">The text field index.</param>
        /// <returns>The average field length.</returns>
        public decimal AverageFieldLength(int field) => _fields[field].AverageLength;

        /// <summary>Documents containing the term in the field (Lucene TermsEnum.docFreq).</summary>
        public int DocFrequency(int field, string term) => Postings(field, term).Length;

        /// <summary>
        /// Gets the number of terms a document holds in a text field.
        /// </summary>
        /// <param name="field">The text field index.</param>
        /// <param name="docId">The document id.</param>
        /// <returns>The term count of that field in that document.</returns>
        public int FieldLength(int field, int docId) => _fields[field].Lengths[docId];

        /// <summary>BM25 idf of a document frequency over this index.</summary>
        public decimal Idf(int df) => Bm25.Idf(df, DocCount);

        /// <summary>One document's posting (binary search), or null.</summary>
        public Posting? PostingFor(int field, string term, int docId)
        {
            Posting[] list = Postings(field, term);
            int lo = 0;
            int hi = list.Length - 1;
            while (lo <= hi)
            {
                int mid = (lo + hi) >> 1;
                int id = list[mid].DocId;
                if (id == docId) { return list[mid]; }
                if (id < docId) { lo = mid + 1; } else { hi = mid - 1; }
            }
            return null;
        }

        /// <summary>The postings of a term in one field, sorted by doc id (empty when absent).</summary>
        public Posting[] Postings(int field, string term)
        {
            Posting[]? list;
            return term != null && _fields[field].Postings.TryGetValue(term, out list) ? list : NoPostings;
        }

        /// <summary>The sorted terms of a field (fuzzy and prefix queries enumerate it).</summary>
        public TermDictionary Terms(int field) => _fields[field].Terms;

        /// <summary>BM25 tf factor of a document from the precomputed length norm.</summary>
        public decimal TfWeight(int field, int docId, int tf) => Bm25.TfFactor(Fields[field].K1, tf, _fields[field].Norm[docId]);

        private sealed class FieldIndex
        {
            public required decimal AverageLength;
            public required int[] Lengths;
            public required decimal[] Norm;
            public required Dictionary<string, Posting[]> Postings;
            public required TermDictionary Terms;
        }
    }
}
