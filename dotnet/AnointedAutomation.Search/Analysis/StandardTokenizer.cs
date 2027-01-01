// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from Apache Lucene lucene/core/src/java/org/apache/lucene/analysis/standard/StandardTokenizer.java
// (with StandardTokenizerImpl.jflex, the UAX#29 word break grammar) and tantivy
// src/tokenizer/simple_tokenizer.rs. Translated from Java and Rust to C#: the JFlex state machine is
// replaced by a hand written scanner for the UAX#29 rules that matter for search (letters and digits form
// words; an apostrophe or period joins letters, a period or comma joins digits, an underscore joins
// anything; ideographs are one token each; long tokens split at the maximum length).

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.Search.Analysis
{
    /// <summary>Unicode word tokenizer modeled on Lucene's StandardTokenizer (UAX#29 word boundaries).</summary>
    public sealed class StandardTokenizer : ITokenizer
    {
        /// <summary>Lucene's StandardAnalyzer.DEFAULT_MAX_TOKEN_LENGTH.</summary>
        public const int DefaultMaxTokenLength = 255;

        private readonly int _maxTokenLength;

        /// <summary>Creates a tokenizer that splits words longer than a limit into chunks.</summary>
        /// <param name="maxTokenLength">Longer runs are split into pieces of this length (Lucene behavior).</param>
        public StandardTokenizer(int maxTokenLength)
        {
            if (maxTokenLength < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxTokenLength));
            }
            _maxTokenLength = maxTokenLength;
        }

        /// <inheritdoc/>
        public List<Token> Tokenize(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }
            List<Token> tokens = new List<Token>();
            int position = 0;
            int i = 0;
            while (i < text.Length)
            {
                char c = text[i];
                if (IsIdeographic(c))
                {
                    tokens.Add(new Token(text.Substring(i, 1), position, 1, i, i + 1, TokenType.Ideographic));
                    position++;
                    i++;
                    continue;
                }
                if (!IsWordChar(c))
                {
                    i++;
                    continue;
                }
                int start = i;
                TokenType type = ReadWord(text, ref i);
                for (int s = start; s < i; s += _maxTokenLength)
                {
                    int len = Math.Min(_maxTokenLength, i - s);
                    tokens.Add(new Token(text.Substring(s, len), position, 1, s, s + len, type));
                    position++;
                }
            }
            return tokens;
        }

        /// <summary>Return whether both neighboring characters are digits.</summary>
        /// <param name="before">The character before the punctuation.</param>
        /// <param name="after">The character after the punctuation.</param>
        /// <returns><c>true</c> if both characters are digits.</returns>
        private static bool BetweenDigits(char before, char after) => char.IsDigit(before) && char.IsDigit(after);

        /// <summary>Return whether both neighboring characters are letters.</summary>
        /// <param name="before">The character before the punctuation.</param>
        /// <param name="after">The character after the punctuation.</param>
        /// <returns><c>true</c> if both characters are letters.</returns>
        private static bool BetweenLetters(char before, char after) => char.IsLetter(before) && char.IsLetter(after);

        /// <summary>Han, Hiragana and Katakana: Lucene emits each as its own token.</summary>
        /// <param name="c">The character to classify.</param>
        /// <returns><c>true</c> if the character is Han, Hiragana or Katakana.</returns>
        private static bool IsIdeographic(char c)
        {
            return (c >= '぀' && c <= 'ヿ')
                || (c >= '㐀' && c <= '䶿')
                || (c >= '一' && c <= '鿿')
                || (c >= '豈' && c <= '﫿');
        }

        /// <summary>UAX#29 MidLetter / MidNum / MidNumLet / ExtendNumLet joins (WB6, WB7, WB11, WB12, WB13a/b).</summary>
        /// <param name="before">The character before the punctuation.</param>
        /// <param name="c">The punctuation character.</param>
        /// <param name="after">The character after the punctuation.</param>
        /// <returns><c>true</c> if the punctuation stays inside the current word.</returns>
        private static bool IsJoiner(char before, char c, char after)
        {
            if (!IsWordChar(after) || IsIdeographic(after))
            {
                return false;
            }
            return JoinsNeighbors(before, c, after);
        }

        /// <summary>Tests whether a character can be part of a word: letters, digits, combining marks and other number characters.</summary>
        /// <param name="c">The character to classify.</param>
        /// <returns><c>true</c> if the character belongs to a word.</returns>
        private static bool IsWordChar(char c)
        {
            if (char.IsLetterOrDigit(c))
            {
                return true;
            }
            UnicodeCategory cat = CharUnicodeInfo.GetUnicodeCategory(c);
            return cat == UnicodeCategory.NonSpacingMark
                || cat == UnicodeCategory.SpacingCombiningMark
                || cat == UnicodeCategory.EnclosingMark
                || cat == UnicodeCategory.LetterNumber
                || cat == UnicodeCategory.OtherNumber;
        }

        /// <summary>Determine which punctuation joins the adjacent characters after boundary validation.</summary>
        /// <param name="before">The character before the punctuation.</param>
        /// <param name="c">The punctuation character.</param>
        /// <param name="after">The character after the punctuation.</param>
        /// <returns><c>true</c> if the punctuation joins the two characters.</returns>
        private static bool JoinsNeighbors(char before, char c, char after)
        {
            switch (c)
            {
                case '_':
                    return true;
                case '\'':
                case '’':
                case ':':
                    return BetweenLetters(before, after);
                case '.':
                    return BetweenLetters(before, after) || BetweenDigits(before, after);
                case ',':
                case ';':
                    return BetweenDigits(before, after);
                default:
                    return false;
            }
        }

        /// <summary>Advance from a non-ideographic word character and classify the complete token before chunking.</summary>
        /// <param name="text">The text being tokenized.</param>
        /// <param name="index">The position of the first character of the word; advanced past the word on return.</param>
        /// <returns>The token type: word, number or alphanumeric.</returns>
        private static TokenType ReadWord(string text, ref int index)
        {
            bool hasLetter = false;
            bool hasDigit = false;
            // The caller starts on a non-ideographic word character.
            while (index < text.Length && !IsIdeographic(text[index]))
            {
                char current = text[index];
                if (IsWordChar(current))
                {
                    hasDigit |= char.IsDigit(current);
                    hasLetter |= char.IsLetter(current);
                }
                else if (index + 1 >= text.Length || !IsJoiner(text[index - 1], current, text[index + 1]))
                {
                    break;
                }
                index++;
            }
            if (!hasDigit)
            {
                return TokenType.Word;
            }
            return hasLetter ? TokenType.Alphanumeric : TokenType.Number;
        }
    }
}
