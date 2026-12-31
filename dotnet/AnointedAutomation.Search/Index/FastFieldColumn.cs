// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from tantivy columnar/src/column/ (Column: one value per doc, optional index) and
// columnar/src/column_values/ with the dictionary encoded string column (columnar/src/column/dictionary_encoded.rs).
// Translated from Rust to C#: plain arrays indexed by doc id instead of bitpacked codecs.

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Search.Index
{
    /// <summary>A column of per document values for filtering and sorting.</summary>
    public sealed class FastFieldColumn
    {
        private readonly decimal[] _decimals;
        private readonly Dictionary<string, int> _dictionary;
        private readonly bool[] _has;
        private readonly long[] _integers;
        private readonly int[][] _ordinals;

        /// <summary>Creates a column from the arrays built for its kind.</summary>
        /// <param name="name">The field name.</param>
        /// <param name="kind">The kind of value held.</param>
        /// <param name="integers">The integer values by document id.</param>
        /// <param name="decimals">The decimal values by document id.</param>
        /// <param name="has">Which documents have a numeric value.</param>
        /// <param name="ordinals">The sorted keyword ordinals by document id.</param>
        /// <param name="dictionary">The ordinal of each keyword.</param>
        private FastFieldColumn(string name, FastFieldKind kind, long[] integers, decimal[] decimals, bool[] has, int[][] ordinals, Dictionary<string, int> dictionary)
        {
            Name = name;
            Kind = kind;
            _integers = integers;
            _decimals = decimals;
            _has = has;
            _ordinals = ordinals;
            _dictionary = dictionary;
        }

        /// <summary>The kind of value the column holds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public FastFieldKind Kind { get; }

        /// <summary>The name of the field.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>
        /// Gets the decimal value of a document.
        /// </summary>
        /// <param name="docId">The document id.</param>
        /// <returns>The decimal value.</returns>
        public decimal Decimal(int docId)
        {
            RequireKind(FastFieldKind.Decimal);
            if (!_has[docId])
            {
                throw new InvalidOperationException("Document " + docId + " has no value in '" + Name + "'.");
            }
            return _decimals[docId];
        }

        /// <summary>
        /// Tells whether a document carries a keyword ordinal.
        /// </summary>
        /// <param name="docId">The document id.</param>
        /// <param name="ordinal">The keyword ordinal from <see cref="Ordinal(string)"/>.</param>
        /// <returns><c>true</c> if the document has that keyword.</returns>
        public bool HasOrdinal(int docId, int ordinal)
        {
            RequireKind(FastFieldKind.Keyword);
            int[] ords = _ordinals[docId];
            return Array.BinarySearch(ords, ordinal) >= 0;
        }

        /// <summary>True when the document has a value (any keyword, for keyword columns).</summary>
        /// <param name="docId">The document id.</param>
        /// <returns><c>true</c> if the document has a value.</returns>
        public bool HasValue(int docId) => Kind == FastFieldKind.Keyword ? _ordinals[docId].Length > 0 : _has[docId];

        /// <summary>
        /// Gets the integer value of a document.
        /// </summary>
        /// <param name="docId">The document id.</param>
        /// <returns>The integer value.</returns>
        public long Integer(int docId)
        {
            RequireKind(FastFieldKind.Integer);
            if (!_has[docId])
            {
                throw new InvalidOperationException("Document " + docId + " has no value in '" + Name + "'.");
            }
            return _integers[docId];
        }

        /// <summary>The numeric value as decimal (integer or decimal columns), for range filters and sorts.</summary>
        /// <param name="docId">The document id.</param>
        /// <returns>The value as a decimal.</returns>
        public decimal Numeric(int docId)
        {
            if (Kind == FastFieldKind.Integer)
            {
                return Integer(docId);
            }
            return Decimal(docId);
        }

        /// <summary>The keyword ordinal, or -1 when the keyword never occurs in the column.</summary>
        /// <param name="keyword">The keyword to look up.</param>
        /// <returns>The ordinal of the keyword, or -1.</returns>
        public int Ordinal(string? keyword)
        {
            RequireKind(FastFieldKind.Keyword);
            int ord;
            return keyword != null && _dictionary.TryGetValue(keyword, out ord) ? ord : -1;
        }

        /// <summary>Reads a fast field from every document into a column.</summary>
        /// <typeparam name="TDocument">The type of the indexed documents.</typeparam>
        /// <param name="def">The definition of the field.</param>
        /// <param name="docs">The documents, in document id order.</param>
        /// <returns>The built column.</returns>
        internal static FastFieldColumn Build<TDocument>(FastFieldDefinition<TDocument> def, IReadOnlyList<TDocument> docs)
        {
            int n = docs.Count;
            switch (def.Kind)
            {
                case FastFieldKind.Integer:
                {
                    long[] values = new long[n];
                    bool[] has = new bool[n];
                    for (int d = 0; d < n; d++)
                    {
                        long? v = def.Integer(docs[d]);
                        if (v.HasValue)
                        {
                            values[d] = v.Value;
                            has[d] = true;
                        }
                    }
                    return new FastFieldColumn(def.Name, def.Kind, values, Array.Empty<decimal>(), has, Array.Empty<int[]>(), new Dictionary<string, int>(StringComparer.Ordinal));
                }
                case FastFieldKind.Decimal:
                {
                    decimal[] values = new decimal[n];
                    bool[] has = new bool[n];
                    for (int d = 0; d < n; d++)
                    {
                        decimal? v = def.Decimal(docs[d]);
                        if (v.HasValue)
                        {
                            values[d] = v.Value;
                            has[d] = true;
                        }
                    }
                    return new FastFieldColumn(def.Name, def.Kind, Array.Empty<long>(), values, has, Array.Empty<int[]>(), new Dictionary<string, int>(StringComparer.Ordinal));
                }
                case FastFieldKind.Keyword:
                    return BuildKeywords(def, docs, n);
                default:
                    throw new InvalidOperationException("Unsupported fast field kind " + def.Kind + ".");
            }
        }

        /// <summary>Adds the ordinals of one document's keywords, assigning new ordinals and skipping nulls and repeats.</summary>
        /// <param name="values">The keywords of the document.</param>
        /// <param name="dictionary">The ordinal of each keyword seen so far.</param>
        /// <param name="buffer">The list the ordinals are added to.</param>
        private static void AddKeywords(IEnumerable<string?> values, Dictionary<string, int> dictionary, List<int> buffer)
        {
            foreach (string? v in values)
            {
                if (v == null)
                {
                    continue;
                }
                int ord;
                if (!dictionary.TryGetValue(v, out ord))
                {
                    ord = dictionary.Count;
                    dictionary[v] = ord;
                }
                if (!buffer.Contains(ord))
                {
                    buffer.Add(ord);
                }
            }
        }

        /// <summary>Builds a keyword column.</summary>
        /// <typeparam name="TDocument">The type of the indexed documents.</typeparam>
        /// <param name="def">The definition of the field.</param>
        /// <param name="docs">The documents, in document id order.</param>
        /// <param name="n">The number of documents.</param>
        /// <returns>The built column.</returns>
        private static FastFieldColumn BuildKeywords<TDocument>(FastFieldDefinition<TDocument> def, IReadOnlyList<TDocument> docs, int n)
        {
            Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.Ordinal);
            int[][] ordinals = new int[n][];
            List<int> buffer = new List<int>();
            for (int d = 0; d < n; d++)
            {
                buffer.Clear();
                IEnumerable<string?>? values = def.Keywords(docs[d]);
                if (values != null)
                {
                    AddKeywords(values, dictionary, buffer);
                }
                buffer.Sort();
                ordinals[d] = buffer.ToArray();
            }
            return new FastFieldColumn(def.Name, def.Kind, Array.Empty<long>(), Array.Empty<decimal>(), Array.Empty<bool>(), ordinals, dictionary);
        }

        /// <summary>Throws unless the column holds the given kind of value.</summary>
        /// <param name="kind">The required kind.</param>
        private void RequireKind(FastFieldKind kind)
        {
            if (Kind != kind)
            {
                throw new InvalidOperationException("Field '" + Name + "' is " + Kind + ", not " + kind + ".");
            }
        }
    }
}
