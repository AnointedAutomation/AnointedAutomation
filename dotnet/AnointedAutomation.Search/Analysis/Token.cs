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

    /// <summary>One token of an analyzed text. <see cref="Position"/> is absolute (0 based) and
    /// <see cref="PositionLength"/> is how many positions the token spans, so a token graph (word
    /// delimiter catenations, multi word synonyms) is a plain list.</summary>
    public sealed class Token
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="Token"/> class.
        /// </summary>
        /// <param name="term">The term.</param>
        /// <param name="position">The position.</param>
        /// <param name="positionLength">The position length.</param>
        /// <param name="startOffset">The start offset.</param>
        /// <param name="endOffset">The end offset.</param>
        /// <param name="type">The type.</param>
        public Token(string term, int position, int positionLength, int startOffset, int endOffset, TokenType type)
        {
            if (term == null)
            {
                throw new ArgumentNullException(nameof(term));
            }
            if (position < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(position));
            }
            if (positionLength < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(positionLength));
            }
            Term = term;
            Position = position;
            PositionLength = positionLength;
            StartOffset = startOffset;
            EndOffset = endOffset;
            Type = type;
        }

        /// <summary>The offset after the last character in the source text.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public int EndOffset { get; }
        /// <summary>The position of the token in the stream.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int Position { get; }
        /// <summary>How many positions the token spans.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int PositionLength { get; }
        /// <summary>The offset of the first character in the source text.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int StartOffset { get; }
        /// <summary>The token text.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Term { get; }
        /// <summary>What produced the token.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public TokenType Type { get; }

        /// <inheritdoc/>
        public override string ToString() => Term + "@" + Position + (PositionLength > 1 ? "+" + PositionLength : string.Empty);

        /// <summary>The same token at another position.</summary>
        /// <param name="position">The new position.</param>
        /// <param name="positionLength">The new number of positions the token spans.</param>
        /// <returns>A copy of the token at the new position and length.</returns>
        public Token WithPosition(int position, int positionLength) =>
            new Token(Term, position, positionLength, StartOffset, EndOffset, Type);

        /// <summary>The same token with another term.</summary>
        /// <param name="term">The new term text.</param>
        /// <returns>A copy of the token with the new term.</returns>
        public Token WithTerm(string term) => new Token(term, Position, PositionLength, StartOffset, EndOffset, Type);
    }
}
