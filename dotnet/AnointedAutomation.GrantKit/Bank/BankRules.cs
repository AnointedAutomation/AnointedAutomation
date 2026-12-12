// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.GrantKit.Bank
{
    /// <summary>
    /// The one place the bank's normalization rules live: a topic tag is trimmed and lower-cased with the invariant
    /// culture, a repeated tag is kept once, and a word is a run of non-whitespace, so the same text always counts the
    /// same words.
    /// </summary>
    internal static class BankRules
    {
        /// <summary>Trims a tag and lower-cases it with the invariant culture.</summary>
        /// <param name="tag">The tag a caller wrote.</param>
        /// <returns>The tag as the bank stores it.</returns>
        /// <exception cref="ArgumentException">The tag is null, empty or whitespace.</exception>
        internal static string NormalizeTag(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag))
            {
                throw new ArgumentException("A topic tag is required.", nameof(tag));
            }
            return tag.Trim().ToLowerInvariant();
        }

        /// <summary>Normalizes every tag, keeps one of each and sorts them in ordinal order.</summary>
        /// <param name="tags">The tags a caller wrote.</param>
        /// <returns>The tags as the bank stores them, with no duplicate, sorted in ordinal order.</returns>
        /// <exception cref="ArgumentNullException">The list is null.</exception>
        /// <exception cref="ArgumentException">One tag is blank.</exception>
        internal static IReadOnlyList<string> NormalizeTags(IReadOnlyList<string> tags)
        {
            if (tags == null)
            {
                throw new ArgumentNullException(nameof(tags));
            }
            SortedSet<string> normalized = new SortedSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < tags.Count; i++)
            {
                normalized.Add(NormalizeTag(tags[i]));
            }
            return new List<string>(normalized).AsReadOnly();
        }

        /// <summary>Counts the words of a text: a run of non-whitespace is one word.</summary>
        /// <param name="text">The text to count.</param>
        /// <returns>The number of words.</returns>
        /// <exception cref="ArgumentNullException">The text is null.</exception>
        internal static int CountWords(string text)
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
