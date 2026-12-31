// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from tantivy src/schema/schema.rs (SchemaBuilder: fixed fields declared up front, text vs fast
// fields) and src/schema/numeric_options.rs. Translated from Rust to C#: fields read from the caller's own
// document type through getters instead of a dynamic Document.

using System;
using System.Collections.Generic;
using AnointedAutomation.Search.Analysis;

namespace AnointedAutomation.Search.Index
{
    /// <summary>The kind of a fast (columnar) field. Zero is reserved.</summary>
    public enum FastFieldKind
    {
        /// <summary>The kind is not set.</summary>
        Unknown = 0,
        /// <summary>Whole numbers.</summary>
        Integer = 1,
        /// <summary>Decimal numbers.</summary>
        Decimal = 2,
        /// <summary>Exact-match keywords, possibly several per document.</summary>
        Keyword = 3,
    }

    /// <summary>A text field: its name, getter (one or many values) and options.</summary>
    /// <typeparam name="TDocument">The type of the indexed documents.</typeparam>
    public sealed class TextFieldDefinition<TDocument>
    {
        /// <summary>Creates a text field definition.</summary>
        /// <param name="name">The field name.</param>
        /// <param name="values">Reads the field texts from a document.</param>
        /// <param name="options">How the field is analyzed and scored.</param>
        internal TextFieldDefinition(string name, Func<TDocument, IEnumerable<string?>?> values, TextFieldOptions options)
        {
            Name = name;
            Values = values;
            Options = options;
        }

        /// <summary>The field name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }
        /// <summary>How the field is analyzed and scored.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public TextFieldOptions Options { get; }
        /// <summary>Reads the field texts from a document.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public Func<TDocument, IEnumerable<string?>?> Values { get; }
    }

    /// <summary>A fast field: one value per document read by filters and sorts.</summary>
    /// <typeparam name="TDocument">The type of the indexed documents.</typeparam>
    public sealed class FastFieldDefinition<TDocument>
    {
        private readonly Func<TDocument, decimal?>? _decimal;
        private readonly Func<TDocument, long?>? _integer;
        private readonly Func<TDocument, IEnumerable<string?>?>? _keywords;

        /// <summary>Creates a fast field definition with the getter that matches its kind.</summary>
        /// <param name="name">The field name.</param>
        /// <param name="kind">The kind of value held.</param>
        /// <param name="integer">Reads the integer value, for integer fields.</param>
        /// <param name="decimalValue">Reads the decimal value, for decimal fields.</param>
        /// <param name="keywords">Reads the keywords, for keyword fields.</param>
        internal FastFieldDefinition(string name, FastFieldKind kind, Func<TDocument, long?>? integer, Func<TDocument, decimal?>? decimalValue, Func<TDocument, IEnumerable<string?>?>? keywords)
        {
            Name = name;
            Kind = kind;
            _integer = integer;
            _decimal = decimalValue;
            _keywords = keywords;
        }

        /// <summary>The kind of value the field holds.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public FastFieldKind Kind { get; }
        /// <summary>The field name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }
        /// <summary>The getter of a decimal field; throws when the field is of another kind.</summary>
        internal Func<TDocument, decimal?> Decimal => Require(_decimal, FastFieldKind.Decimal);
        /// <summary>The getter of an integer field; throws when the field is of another kind.</summary>
        internal Func<TDocument, long?> Integer => Require(_integer, FastFieldKind.Integer);
        /// <summary>The getter of a keyword field; throws when the field is of another kind.</summary>
        internal Func<TDocument, IEnumerable<string?>?> Keywords => Require(_keywords, FastFieldKind.Keyword);

        /// <summary>Returns a getter, throwing when the field was not defined with it.</summary>
        /// <typeparam name="T">The type of value the getter reads.</typeparam>
        /// <param name="getter">The stored getter, or <c>null</c>.</param>
        /// <param name="expected">The kind the caller asked for.</param>
        /// <returns>The getter.</returns>
        private Func<TDocument, T> Require<T>(Func<TDocument, T>? getter, FastFieldKind expected)
        {
            if (getter == null)
            {
                throw new InvalidOperationException("Fast field '" + Name + "' is " + Kind + ", not " + expected + ".");
            }
            return getter;
        }
    }

    /// <summary>The fixed field layout of an index over <typeparamref name="TDocument"/>.</summary>
    /// <typeparam name="TDocument">The type of the indexed documents.</typeparam>
    public sealed class SearchSchema<TDocument>
    {
        /// <summary>Gap between the values of a multi valued text field, so a phrase never spans two values (Lucene positionIncrementGap).</summary>
        public const int MultiValuePositionGap = 100;

        private readonly List<FastFieldDefinition<TDocument>> _fast = new List<FastFieldDefinition<TDocument>>();
        private readonly HashSet<string> _names = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<TextFieldDefinition<TDocument>> _text = new List<TextFieldDefinition<TDocument>>();

        /// <summary>Creates an empty schema that analyzes text fields with the given analyzer.</summary>
        /// <param name="analyzer">Analyzer for indexed text and query text (stemming, if any, is a filter in it).</param>
        public SearchSchema(TextAnalyzer analyzer)
        {
            if (analyzer == null)
            {
                throw new ArgumentNullException(nameof(analyzer));
            }
            Analyzer = analyzer;
        }

        /// <summary>The analyzer applied to every text field.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public TextAnalyzer Analyzer { get; }


        /// <summary>The fast fields added so far.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyList<FastFieldDefinition<TDocument>> FastFields => _fast;

        /// <summary>The text fields added so far.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<TextFieldDefinition<TDocument>> TextFields => _text;

        /// <summary>
        /// Adds a decimal fast field to the schema.
        /// </summary>
        /// <param name="name">The field name.</param>
        /// <param name="value">Reads the value from a document, or null when it has none.</param>
        /// <returns>This schema, for chaining.</returns>
        public SearchSchema<TDocument> AddDecimal(string name, Func<TDocument, decimal?> value)
        {
            CheckName(name);
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }
            _fast.Add(new FastFieldDefinition<TDocument>(name, FastFieldKind.Decimal, null, value, null));
            return this;
        }

        /// <summary>
        /// Adds an integer fast field to the schema.
        /// </summary>
        /// <param name="name">The field name.</param>
        /// <param name="value">Reads the value from a document, or null when it has none.</param>
        /// <returns>This schema, for chaining.</returns>
        public SearchSchema<TDocument> AddInteger(string name, Func<TDocument, long?> value)
        {
            CheckName(name);
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }
            _fast.Add(new FastFieldDefinition<TDocument>(name, FastFieldKind.Integer, value, null, null));
            return this;
        }

        /// <summary>Exact match keywords (store ids, lanes, tags) compared ordinally, unanalyzed.</summary>
        /// <param name="name">The field name.</param>
        /// <param name="values">Reads the keywords of a document.</param>
        /// <returns>This schema, so that calls can be chained.</returns>
        public SearchSchema<TDocument> AddKeyword(string name, Func<TDocument, IEnumerable<string?>?> values)
        {
            CheckName(name);
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }
            _fast.Add(new FastFieldDefinition<TDocument>(name, FastFieldKind.Keyword, null, null, values));
            return this;
        }

        /// <summary>
        /// Adds a single-valued text field to the schema.
        /// </summary>
        /// <param name="name">The field name.</param>
        /// <param name="value">Reads the field text from a document.</param>
        /// <param name="options">How the field is analyzed and scored.</param>
        /// <returns>This schema, for chaining.</returns>
        public SearchSchema<TDocument> AddText(string name, Func<TDocument, string?> value, TextFieldOptions options)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }
            return AddTextList(name, doc => new[] { value(doc) }, options);
        }

        /// <summary>
        /// Adds a multi-valued text field to the schema.
        /// </summary>
        /// <param name="name">The field name.</param>
        /// <param name="values">Reads the field texts from a document.</param>
        /// <param name="options">How the field is analyzed and scored.</param>
        /// <returns>This schema, for chaining.</returns>
        public SearchSchema<TDocument> AddTextList(string name, Func<TDocument, IEnumerable<string?>?> values, TextFieldOptions options)
        {
            CheckName(name);
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            options.Validate(name);
            _text.Add(new TextFieldDefinition<TDocument>(name, values, options));
            return this;
        }

        /// <summary>Finds the position of a text field.</summary>
        /// <param name="name">The field name.</param>
        /// <returns>The index of the field; throws when no text field has the name.</returns>
        internal int TextFieldIndex(string name)
        {
            for (int i = 0; i < _text.Count; i++)
            {
                if (string.Equals(_text[i].Name, name, StringComparison.Ordinal))
                {
                    return i;
                }
            }
            throw new ArgumentException("Unknown text field '" + name + "'.", nameof(name));
        }

        /// <summary>Reserves a field name, throwing when it is blank or already taken.</summary>
        /// <param name="name">The field name.</param>
        private void CheckName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Field name is required.", nameof(name));
            }
            if (!_names.Add(name))
            {
                throw new ArgumentException("Field '" + name + "' is already defined.", nameof(name));
            }
        }
    }
}
