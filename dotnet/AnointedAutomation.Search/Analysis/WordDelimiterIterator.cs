// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Ported from Apache Lucene lucene/analysis/common/src/java/org/apache/lucene/analysis/miscellaneous/WordDelimiterIterator.java.
// Translated from Java to C#: Character.getType became CharUnicodeInfo.GetUnicodeCategory; the logic is unchanged.

using System;
using System.Globalization;

namespace AnointedAutomation.Search.Analysis
{
    /// <summary>Iterates the subwords of a token by the word delimiter rules (case changes, letter to digit
    /// changes, delimiter characters, English possessives).</summary>
    internal sealed class WordDelimiterIterator
    {
        internal const int Alpha = 0x03;
        internal const int AlphaNum = 0x07;
        internal const int Digit = 0x04;
        internal const int Done = -1;
        internal const int Lower = 0x01;
        internal const int SubwordDelim = 0x08;
        internal const int Upper = 0x02;

        private static readonly byte[] DefaultTable = BuildDefaultTable();
        private readonly bool _splitOnCaseChange;
        private readonly bool _splitOnNumerics;
        private readonly bool _stemEnglishPossessive;
        internal int Current;
        internal int End;
        private int _endBounds;
        private bool _hasFinalPossessive;
        private int _length;
        private bool _skipPossessive;
        private int _startBounds;

        private char[] _text = Array.Empty<char>();

        /// <summary>Creates an iterator over the subwords of a token.</summary>
        /// <param name="splitOnCaseChange">Whether a change from lower to upper case starts a new subword.</param>
        /// <param name="splitOnNumerics">Whether a change between letters and digits starts a new subword.</param>
        /// <param name="stemEnglishPossessive">Whether a trailing "'s" is removed from subwords.</param>
        internal WordDelimiterIterator(bool splitOnCaseChange, bool splitOnNumerics, bool stemEnglishPossessive)
        {
            _splitOnCaseChange = splitOnCaseChange;
            _splitOnNumerics = splitOnNumerics;
            _stemEnglishPossessive = stemEnglishPossessive;
        }

        /// <summary>Classifies a character from its Unicode category.</summary>
        /// <param name="ch">The character to classify.</param>
        /// <returns>The type flags of the character.</returns>
        internal static int GetType(char ch)
        {
            UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(ch);
            switch (category)
            {
                case UnicodeCategory.UppercaseLetter:
                    return Upper;
                case UnicodeCategory.LowercaseLetter:
                    return Lower;
                case UnicodeCategory.DecimalDigitNumber:
                case UnicodeCategory.LetterNumber:
                case UnicodeCategory.OtherNumber:
                    return Digit;
                case UnicodeCategory.Surrogate:
                    return Alpha | Digit;
                default:
                    return GetLetterOrDelimiterType(category);
            }
        }

        /// <summary>Tests type flags for letters.</summary>
        /// <param name="type">The type flags.</param>
        /// <returns><c>true</c> if the type is lower case, upper case or both.</returns>
        internal static bool IsAlpha(int type) => (type & Alpha) != 0;

        /// <summary>Tests type flags for digits.</summary>
        /// <param name="type">The type flags.</param>
        /// <returns><c>true</c> if the type is a digit.</returns>
        internal static bool IsDigit(int type) => (type & Digit) != 0;

        /// <summary>Tells whether the current subword is the whole token once leading and trailing delimiters and a possessive are ignored.</summary>
        /// <returns><c>true</c> if the token holds a single word.</returns>
        internal bool IsSingleWord()
        {
            if (_hasFinalPossessive)
            {
                return Current == _startBounds && End == _endBounds - 2;
            }
            return Current == _startBounds && End == _endBounds;
        }

        /// <summary>Tests type flags for delimiters.</summary>
        /// <param name="type">The type flags.</param>
        /// <returns><c>true</c> if the type separates subwords.</returns>
        internal static bool IsSubwordDelim(int type) => (type & SubwordDelim) != 0;

        /// <summary>Tests type flags for upper case.</summary>
        /// <param name="type">The type flags.</param>
        /// <returns><c>true</c> if the type is upper case.</returns>
        internal static bool IsUpper(int type) => (type & Upper) != 0;

        /// <summary>Advances to the next subword.</summary>
        /// <returns>The end index of the subword, or <c>Done</c> when there are no more.</returns>
        internal int Next()
        {
            Current = End;
            if (Current == Done)
            {
                return Done;
            }
            if (_skipPossessive)
            {
                Current += 2;
                _skipPossessive = false;
            }
            int lastType = 0;
            while (Current < _endBounds)
            {
                lastType = CharType(_text[Current]);
                if (!IsSubwordDelim(lastType))
                {
                    break;
                }
                Current++;
            }
            if (Current >= _endBounds)
            {
                return End = Done;
            }
            for (End = Current + 1; End < _endBounds; End++)
            {
                int type = CharType(_text[End]);
                if (IsBreak(lastType, type))
                {
                    break;
                }
                lastType = type;
            }
            if (End < _endBounds - 1 && EndsWithPossessive(End + 2))
            {
                _skipPossessive = true;
            }
            return End;
        }

        /// <summary>Loads a new token and resets the iterator.</summary>
        /// <param name="text">The characters of the token.</param>
        /// <param name="length">The number of characters that belong to the token.</param>
        internal void SetText(char[] text, int length)
        {
            _text = text;
            _length = _endBounds = length;
            Current = _startBounds = End = 0;
            _skipPossessive = _hasFinalPossessive = false;
            SetBounds();
        }

        /// <summary>Gets the type of the current subword, reporting letter case types as alphabetic.</summary>
        /// <returns>The type flags, or 0 when the iteration is done.</returns>
        internal int Type()
        {
            if (End == Done)
            {
                return 0;
            }
            int type = CharType(_text[Current]);
            switch (type)
            {
                case Lower:
                case Upper:
                    return Alpha;
                default:
                    return type;
            }
        }

        /// <summary>Precomputes the type of each of the first 256 characters.</summary>
        /// <returns>The lookup table indexed by character code.</returns>
        private static byte[] BuildDefaultTable()
        {
            byte[] tab = new byte[256];
            for (int i = 0; i < 256; i++)
            {
                char c = (char)i;
                byte code = 0;
                if (char.IsLower(c))
                {
                    code |= Lower;
                }
                else if (char.IsUpper(c))
                {
                    code |= Upper;
                }
                else if (char.IsDigit(c))
                {
                    code |= Digit;
                }
                if (code == 0)
                {
                    code = SubwordDelim;
                }
                tab[i] = code;
            }
            return tab;
        }

        /// <summary>Gets the type of a character, using the table for the first 256 code points.</summary>
        /// <param name="ch">The character to classify.</param>
        /// <returns>The type flags of the character.</returns>
        private static int CharType(char ch)
        {
            if (ch < DefaultTable.Length)
            {
                return DefaultTable[ch];
            }
            return GetType(ch);
        }

        /// <summary>Tests for an English possessive ending that follows a letter.</summary>
        /// <param name="pos">The index of the apostrophe candidate.</param>
        /// <returns><c>true</c> if <c>'s</c> ends a subword at the position.</returns>
        private bool EndsWithPossessive(int pos)
        {
            return _stemEnglishPossessive
                && pos > 2
                && _text[pos - 2] == '\''
                && (_text[pos - 1] == 's' || _text[pos - 1] == 'S')
                && IsAlpha(CharType(_text[pos - 3]))
                && (pos == _endBounds || IsSubwordDelim(CharType(_text[pos])));
        }

        /// <summary>Maps a Unicode category to subword type flags.</summary>
        /// <param name="category">The Unicode category of the character.</param>
        /// <returns>The type flags for the category.</returns>
        private static int GetLetterOrDelimiterType(UnicodeCategory category)
        {
            switch (category)
            {
                case UnicodeCategory.TitlecaseLetter:
                case UnicodeCategory.ModifierLetter:
                case UnicodeCategory.OtherLetter:
                case UnicodeCategory.NonSpacingMark:
                case UnicodeCategory.EnclosingMark:
                case UnicodeCategory.SpacingCombiningMark:
                    return Alpha;
                default:
                    return SubwordDelim;
            }
        }

        /// <summary>Tests for a change between letters and digits.</summary>
        /// <param name="previous">The type of the preceding character.</param>
        /// <param name="current">The type of the current character.</param>
        /// <returns><c>true</c> if one side is a letter and the other a digit.</returns>
        private static bool IsAlphaNumericBoundary(int previous, int current) =>
            (IsAlpha(previous) && IsDigit(current)) || (IsDigit(previous) && IsAlpha(current));

        /// <summary>Decides whether a subword ends between two characters under the configured options.</summary>
        /// <param name="lastType">The type of the preceding character.</param>
        /// <param name="type">The type of the current character.</param>
        /// <returns><c>true</c> if the characters belong to different subwords.</returns>
        private bool IsBreak(int lastType, int type)
        {
            if ((type & lastType) != 0)
            {
                return false;
            }
            if (!_splitOnCaseChange && IsAlpha(lastType) && IsAlpha(type))
            {
                return false;
            }
            else if (IsUpper(lastType) && IsAlpha(type))
            {
                return false;
            }
            else if (!_splitOnNumerics && IsAlphaNumericBoundary(lastType, type))
            {
                return false;
            }
            return true;
        }

        /// <summary>Trims leading and trailing delimiters from the token and notes whether it ends with a possessive.</summary>
        private void SetBounds()
        {
            while (_startBounds < _length && IsSubwordDelim(CharType(_text[_startBounds])))
            {
                _startBounds++;
            }
            while (_endBounds > _startBounds && IsSubwordDelim(CharType(_text[_endBounds - 1])))
            {
                _endBounds--;
            }
            if (EndsWithPossessive(_endBounds))
            {
                _hasFinalPossessive = true;
            }
            Current = _startBounds;
        }
    }
}
