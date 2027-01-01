// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from tantivy src/schema/text_options.rs (TextFieldIndexing: index record option, positions) and
// Apache Lucene lucene/core/src/java/org/apache/lucene/document/FieldType.java with per-field BM25Similarity
// parameters. Translated from Rust and Java to C#.

using System;

namespace AnointedAutomation.Search.Index
{
    /// <summary>How a text field is indexed and scored. Every property is required.</summary>
    public sealed class TextFieldOptions
    {
        /// <summary>BM25 length normalization, 0 to 1 (Lucene/tantivy default 0.75).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public required decimal B { get; init; }

        /// <summary>Multiplier on this field's BM25 score (Lucene BoostQuery).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public required decimal Boost { get; init; }

        /// <summary>BM25 term frequency saturation (Lucene/tantivy default 1.2).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public required decimal K1 { get; init; }

        /// <summary>Keep word positions (phrase queries read them).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public required bool Positions { get; init; }

        /// <summary>Throws when a scoring option is out of range.</summary>
        /// <param name="field">The field name, used in the error.</param>
        internal void Validate(string field) => ValidateScoring(field, Boost, K1, B);

        /// <summary>Checks that the boost and K1 are positive and that B is between 0 and 1.</summary>
        /// <param name="field">The field name, used in the error.</param>
        /// <param name="Boost">The score multiplier of the field.</param>
        /// <param name="K1">The BM25 term frequency saturation.</param>
        /// <param name="B">The BM25 length normalization weight.</param>
        private static void ValidateScoring(string field, decimal Boost, decimal K1, decimal B)
        {
            if (Boost <= 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(Boost), "Field " + field + ": Boost must be positive.");
            }
            if (K1 <= 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(K1), "Field " + field + ": K1 must be positive.");
            }
            if (B < 0m || B > 1m)
            {
                throw new ArgumentOutOfRangeException(nameof(B), "Field " + field + ": B must be between 0 and 1.");
            }
        }
    }
}
