// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from Apache Lucene lucene/core/src/java/org/apache/lucene/search/ (BooleanClause.Occur, TermQuery,
// PhraseQuery, FuzzyQuery) and tantivy src/query/ (Occur, TermQuery, PhraseQuery, FuzzyTermQuery).
// Translated from Java and Rust to C# as a small typed query model.

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Search.Query
{
    /// <summary>How a clause takes part in matching. Zero is reserved.</summary>
    public enum Occur
    {
        /// <summary>The occurrence is not set.</summary>
        Unknown = 0,
        /// <summary>Required; scores.</summary>
        Must = 1,
        /// <summary>Optional; scores when it matches. With no Must clause at least one Should must match.</summary>
        Should = 2,
        /// <summary>Excludes matching documents.</summary>
        MustNot = 3,
    }
}
