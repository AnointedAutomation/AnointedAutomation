// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from Apache Lucene (CharTermAttribute, PositionIncrementAttribute, PositionLengthAttribute,
// OffsetAttribute, TypeAttribute in lucene/core/src/java/org/apache/lucene/analysis/tokenattributes/) and
// tantivy tokenizer-api/src/lib.rs (Token). Translated from Java and Rust to C#: the attribute set is one
// immutable class with an absolute position instead of a position increment.

using System;

namespace AnointedAutomation.Search.Analysis
{
    /// <summary>What produced a token. Zero is reserved.</summary>
    public enum TokenType
    {
        /// <summary>The type is not set.</summary>
        Unknown = 0,
        /// <summary>A word made of letters.</summary>
        Word = 1,
        /// <summary>A number.</summary>
        Number = 2,
        /// <summary>A token mixing letters and digits.</summary>
        Alphanumeric = 3,
        /// <summary>An ideographic character such as a Han character.</summary>
        Ideographic = 4,
        /// <summary>Several parts joined into one token.</summary>
        Catenation = 5,
        /// <summary>Adjacent terms combined into one token.</summary>
        Shingle = 6,
        /// <summary>A token added as a synonym of another term.</summary>
        Synonym = 7,
        /// <summary>An n-gram cut from a term.</summary>
        Gram = 8,
    }
}
