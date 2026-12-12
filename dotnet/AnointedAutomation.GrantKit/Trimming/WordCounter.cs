// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;

namespace AnointedAutomation.GrantKit.Trimming
{
    /// <summary>
    /// Counts the words of a text by the rule the caller chose. The trimmer, the mapper and a renderer all count the
    /// same way, so a field that says 50 words holds 50 words everywhere.
    /// </summary>
    public static class WordCounter
    {
        /// <summary>Counts the words of a text.</summary>
        /// <param name="text">The text to count. Not null.</param>
        /// <param name="wordCounting">Whitespace or Unicode; not <see cref="WordCounting.None"/>.</param>
        /// <returns>The number of words.</returns>
        /// <exception cref="ArgumentNullException">The text is null.</exception>
        /// <exception cref="ArgumentException">The counting rule is <see cref="WordCounting.None"/>.</exception>
        public static int Count(string text, WordCounting wordCounting)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }
            if (wordCounting == WordCounting.None)
            {
                throw new ArgumentException("A word count needs a rule: Whitespace or Unicode.", nameof(wordCounting));
            }
            int words = 0;
            int position = 0;
            if (wordCounting == WordCounting.Unicode)
            {
                TextElementEnumerator elements = StringInfo.GetTextElementEnumerator(text);
                while (elements.MoveNext())
                {
                    string element = elements.GetTextElement();
                    if (IsWhitespace(element))
                    {
                        position = 0;
                        continue;
                    }
                    if (position == 0)
                    {
                        words++;
                    }
                    position++;
                }
                return words;
            }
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

        private static bool IsWhitespace(string element)
        {
            if (element.Length == 0)
            {
                return true;
            }
            for (int i = 0; i < element.Length; i++)
            {
                if (!char.IsWhiteSpace(element[i]))
                {
                    return false;
                }
            }
            return true;
        }
    }
}
