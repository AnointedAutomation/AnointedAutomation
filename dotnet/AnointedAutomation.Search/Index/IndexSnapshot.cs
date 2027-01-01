// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from tantivy src/core/searcher.rs (Searcher: an immutable snapshot of segment readers) and
// src/core/segment_reader.rs, with Apache Lucene lucene/core/src/java/org/apache/lucene/index/DirectoryReader.java
// (point in time reader). Translated from Rust and Java to C#: one in-memory segment holding the documents,
// the inverted index and the fast field columns.

using System;
using System.Collections.Generic;
using AnointedAutomation.Search.Analysis;
using System.Linq;

namespace AnointedAutomation.Search.Index
{
    /// <summary>A point in time, read only view of an indexed document list. Safe for concurrent searches.</summary>
    /// <typeparam name="TDocument">The type of the indexed documents.</typeparam>
    public sealed class IndexSnapshot<TDocument>
    {
        private readonly Dictionary<string, FastFieldColumn> _columns;

        /// <summary>Creates a snapshot of an index and its columns.</summary>
        /// <param name="documents">The indexed documents, in document id order.</param>
        /// <param name="index">The inverted index over the text fields.</param>
        /// <param name="columns">The fast field columns keyed by field name.</param>
        /// <param name="generation">The number of the rebuild that produced the snapshot.</param>
        internal IndexSnapshot(IReadOnlyList<TDocument> documents, InvertedIndex index, Dictionary<string, FastFieldColumn> columns, long generation)
        {
            Documents = documents;
            Index = index;
            _columns = columns;
            Generation = generation;
        }

        /// <summary>The indexed documents, addressed by document id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<TDocument> Documents { get; }

        /// <summary>Increases by one on every rebuild.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public long Generation { get; }

        /// <summary>The inverted index over the text fields.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public InvertedIndex Index { get; }

        /// <summary>
        /// Gets a fast field column by name.
        /// </summary>
        /// <param name="name">The fast field name.</param>
        /// <returns>The column.</returns>
        public FastFieldColumn Column(string name)
        {
            FastFieldColumn? column;
            if (name == null || !_columns.TryGetValue(name, out column))
            {
                throw new ArgumentException("Unknown fast field '" + name + "'.", nameof(name));
            }
            return column;
        }

        /// <summary>Indexes the documents into a new snapshot.</summary>
        /// <param name="schema">The schema of the index.</param>
        /// <param name="textFields">The text fields to index.</param>
        /// <param name="fastFields">The fast fields to build columns for.</param>
        /// <param name="documents">The documents to index.</param>
        /// <param name="generation">The number of this rebuild.</param>
        /// <returns>The new snapshot.</returns>
        internal static IndexSnapshot<TDocument> Build(SearchSchema<TDocument> schema, IReadOnlyList<TextFieldDefinition<TDocument>> textFields, IReadOnlyList<FastFieldDefinition<TDocument>> fastFields, IReadOnlyList<TDocument> documents, long generation)
        {
            TDocument[] docs = new TDocument[documents.Count];
            for (int i = 0; i < documents.Count; i++)
            {
                // TDocument has no class constraint, so == is not available here and ReferenceEquals keeps the same
                // check the 'is null' pattern makes (a boxed value type is never null).
                if (ReferenceEquals(documents[i], null))
                {
                    throw new ArgumentException("Document " + i + " is null.", nameof(documents));
                }
                docs[i] = documents[i];
            }
            List<TextFieldOptions> options = new List<TextFieldOptions>(textFields.Count);
            List<string> names = new List<string>(textFields.Count);
            foreach (TextFieldDefinition<TDocument> f in textFields)
            {
                options.Add(f.Options);
                names.Add(f.Name);
            }
            List<List<string>[]> texts = new List<List<string>[]>(docs.Length);
            foreach (TDocument doc in docs)
            {
                List<string>[] perField = new List<string>[textFields.Count];
                for (int f = 0; f < textFields.Count; f++)
                {
                    List<string> values = new List<string>();
                    IEnumerable<string?>? raw = textFields[f].Values(doc);
                    if (raw != null)
                    {
                        foreach (string v in raw.OfType<string>().Where(v => !string.IsNullOrWhiteSpace(v)))
                        {
                            values.Add(v);
                        }
                    }
                    perField[f] = values;
                }
                texts.Add(perField);
            }
            InvertedIndex index = new InvertedIndex(options, names, texts, schema.Analyzer);
            Dictionary<string, FastFieldColumn> columns = new Dictionary<string, FastFieldColumn>(StringComparer.Ordinal);
            foreach (FastFieldDefinition<TDocument> f in fastFields)
            {
                columns[f.Name] = FastFieldColumn.Build(f, docs);
            }
            return new IndexSnapshot<TDocument>(docs, index, columns, generation);
        }
    }
}
