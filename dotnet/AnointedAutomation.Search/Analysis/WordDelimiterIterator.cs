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

        internal WordDelimiterIterator(bool splitOnCaseChange, bool splitOnNumerics, bool stemEnglishPossessive)
        {
            _splitOnCaseChange = splitOnCaseChange;
            _splitOnNumerics = splitOnNumerics;
            _stemEnglishPossessive = stemEnglishPossessive;
        }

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

        internal static bool IsAlpha(int type) => (type & Alpha) != 0;

        internal static bool IsDigit(int type) => (type & Digit) != 0;

        internal bool IsSingleWord()
        {
            if (_hasFinalPossessive)
            {
                return Current == _startBounds && End == _endBounds - 2;
            }
            return Current == _startBounds && End == _endBounds;
        }

        internal static bool IsSubwordDelim(int type) => (type & SubwordDelim) != 0;

        internal static bool IsUpper(int type) => (type & Upper) != 0;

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

        internal void SetText(char[] text, int length)
        {
            _text = text;
            _length = _endBounds = length;
            Current = _startBounds = End = 0;
            _skipPossessive = _hasFinalPossessive = false;
            SetBounds();
        }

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

        private static int CharType(char ch)
        {
            if (ch < DefaultTable.Length)
            {
                return DefaultTable[ch];
            }
            return GetType(ch);
        }

        private bool EndsWithPossessive(int pos)
        {
            return _stemEnglishPossessive
                && pos > 2
                && _text[pos - 2] == '\''
                && (_text[pos - 1] == 's' || _text[pos - 1] == 'S')
                && IsAlpha(CharType(_text[pos - 3]))
                && (pos == _endBounds || IsSubwordDelim(CharType(_text[pos])));
        }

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

        private static bool IsAlphaNumericBoundary(int previous, int current) =>
            (IsAlpha(previous) && IsDigit(current)) || (IsDigit(previous) && IsAlpha(current));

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
