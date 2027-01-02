// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from Apache Lucene lucene/analysis/common/src/java/org/apache/lucene/analysis/miscellaneous/WordDelimiterGraphFilter.java.
// Translated from Java to C#: the flag int became WordDelimiterOptions, the attribute stream became a
// token list with absolute positions; bufferWordParts, the concatenation rules and the part sort (start
// offset ascending, end offset descending, stable) are unchanged. Protected words and custom char type
// tables are not ported.

using System;
using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.Search.Analysis
{
    /// <summary>Which word delimiter outputs to produce (Lucene's WordDelimiterGraphFilter flags).</summary>
    public sealed class WordDelimiterOptions
    {
        /// <summary>Whether to emit all parts joined into one token.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool CatenateAll { get; init; }
        /// <summary>Whether to emit the number parts joined into one token.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool CatenateNumbers { get; init; }
        /// <summary>Whether to emit the word parts joined into one token.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool CatenateWords { get; init; }
        /// <summary>Whether to emit the number parts of a split term.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool GenerateNumberParts { get; init; }
        /// <summary>Whether to emit the word parts of a split term.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public bool GenerateWordParts { get; init; }
        /// <summary>Whether to also emit the original term.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public bool PreserveOriginal { get; init; }
        /// <summary>Whether to split where letter case changes.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public bool SplitOnCaseChange { get; init; }
        /// <summary>Whether to split between letters and digits.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public bool SplitOnNumerics { get; init; }
        /// <summary>Whether to remove a trailing possessive "s".</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public bool StemEnglishPossessive { get; init; }
    }
}
