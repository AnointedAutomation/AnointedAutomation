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

    /// <summary>A text field: its name, getter (one or many values) and options.</summary>
    public sealed class TextFieldDefinition<TDocument>
    {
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
}
