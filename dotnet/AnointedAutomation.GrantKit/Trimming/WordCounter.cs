// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.GrantKit.Trimming
{
    /// <summary>
    /// Counts words the way a funder form does, with a mode that is always explicit.
    /// </summary>
    public static class WordCounter
    {
        /// <summary>Counts the words in one text.</summary>
        /// <param name="text">The text to count. Not null.</param>
        /// <param name="mode">How to split words. <see cref="WordCounting.None"/> is rejected.</param>
        /// <returns>The word count.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        /// <exception cref="ArgumentException">The mode is None or unknown.</exception>
        public static int Count(string text, WordCounting mode)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }
            if (mode == WordCounting.Whitespace)
            {
                return CountRuns(text, false);
            }
            if (mode == WordCounting.Unicode)
            {
                return CountRuns(text, true);
            }
            throw new ArgumentException("Word counting needs a mode other than None, not " + mode + ".", nameof(mode));
        }

        private static int CountRuns(string text, bool splitOnPunctuation)
        {
            int count = 0;
            bool inWord = false;
            for (int i = 0; i < text.Length; i++)
            {
                char current = text[i];
                bool separator = char.IsWhiteSpace(current);
                if (splitOnPunctuation)
                {
                    if (char.IsPunctuation(current) && current != '-' && current != '\'')
                    {
                        separator = true;
                    }
                }
                if (separator)
                {
                    inWord = false;
                }
                else if (!inWord)
                {
                    count++;
                    inWord = true;
                }
            }
            return count;
        }
    }
}
