// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;
using System.Text;
using AnointedAutomation.GrantKit.Templates;

namespace AnointedAutomation.GrantKit.Text
{
    /// <summary>
    /// Cuts text to a report field's limit and says what it removed. A word is a run of non-whitespace, the same rule the
    /// answer bank counts by, so a limit of 20 words keeps the first 20 words of the text. The type is pure: the same
    /// text and limit always give the same result, and nothing reads the machine clock or a culture.
    /// </summary>
    public static class TextTrimmer
    {
        /// <summary>Cuts text to a limit.</summary>
        /// <param name="text">The text to cut.</param>
        /// <param name="limit">The most the result may hold, in <paramref name="unit"/>. 1 or more.</param>
        /// <param name="unit">Words or characters.</param>
        /// <returns>The text that fits, the text removed and whether anything was removed.</returns>
        /// <exception cref="ArgumentNullException">The text is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The limit is below 1.</exception>
        /// <exception cref="ArgumentException">The unit is not words or characters.</exception>
        public static TrimResult Trim(string text, int limit, LimitUnit unit)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }
            if (limit < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(limit),
                    "A limit is 1 or more, not " + limit.ToString(CultureInfo.InvariantCulture) + ".");
            }
            if (unit == LimitUnit.None || (unit != LimitUnit.Characters && unit != LimitUnit.Words))
            {
                throw new ArgumentException("A trim counts words or characters.", nameof(unit));
            }
            if (unit == LimitUnit.Characters)
            {
                return TrimCharacters(text, limit);
            }
            return TrimWords(text, limit);
        }

        private static TrimResult TrimCharacters(string text, int limit)
        {
            if (text.Length <= limit)
            {
                return new TrimResult(text, null, false);
            }
            int keep = limit;
            if (!char.IsWhiteSpace(text[keep]))
            {
                // The cut lands inside a word: go back to the last gap so the field does not end in half a word.
                int gap = keep - 1;
                while (gap > 0 && !char.IsWhiteSpace(text[gap]))
                {
                    gap--;
                }
                if (gap > 0)
                {
                    keep = gap;
                }
            }
            while (keep > 0 && char.IsWhiteSpace(text[keep - 1]))
            {
                keep--;
            }
            string kept = text.Substring(0, keep);
            string removed = text.Substring(keep);
            return new TrimResult(kept, removed, true);
        }

        private static TrimResult TrimWords(string text, int limit)
        {
            int words = CountWords(text);
            if (words <= limit)
            {
                return new TrimResult(text, null, false);
            }
            StringBuilder builder = new StringBuilder();
            int kept = 0;
            int position = 0;
            int end = 0;
            while (position < text.Length && kept < limit)
            {
                while (position < text.Length && char.IsWhiteSpace(text[position]))
                {
                    position++;
                }
                if (position >= text.Length)
                {
                    break;
                }
                int start = position;
                while (position < text.Length && !char.IsWhiteSpace(text[position]))
                {
                    position++;
                }
                if (kept > 0)
                {
                    builder.Append(' ');
                }
                builder.Append(text, start, position - start);
                kept++;
                end = position;
            }
            string removed = text.Substring(end).TrimStart();
            return new TrimResult(builder.ToString(), removed, true);
        }

        /// <summary>Counts the words of a text, where a word is a run of non-whitespace.</summary>
        /// <param name="text">The text to count.</param>
        /// <returns>The number of words.</returns>
        /// <exception cref="ArgumentNullException">The text is null.</exception>
        public static int CountWords(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }
            int words = 0;
            bool inWord = false;
            for (int i = 0; i < text.Length; i++)
            {
                if (char.IsWhiteSpace(text[i]))
                {
                    inWord = false;
                }
                else if (!inWord)
                {
                    words++;
                    inWord = true;
                }
            }
            return words;
        }
    }
}
