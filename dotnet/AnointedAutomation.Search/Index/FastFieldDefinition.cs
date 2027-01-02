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

    /// <summary>A fast field: one value per document read by filters and sorts.</summary>
    public sealed class FastFieldDefinition<TDocument>
    {
        private readonly Func<TDocument, decimal?>? _decimal;
        private readonly Func<TDocument, long?>? _integer;
        private readonly Func<TDocument, IEnumerable<string?>?>? _keywords;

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
        internal Func<TDocument, decimal?> Decimal => Require(_decimal, FastFieldKind.Decimal);
        internal Func<TDocument, long?> Integer => Require(_integer, FastFieldKind.Integer);
        internal Func<TDocument, IEnumerable<string?>?> Keywords => Require(_keywords, FastFieldKind.Keyword);

        private Func<TDocument, T> Require<T>(Func<TDocument, T>? getter, FastFieldKind expected)
        {
            if (getter == null)
            {
                throw new InvalidOperationException("Fast field '" + Name + "' is " + Kind + ", not " + expected + ".");
            }
            return getter;
        }
    }
}
