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
}
