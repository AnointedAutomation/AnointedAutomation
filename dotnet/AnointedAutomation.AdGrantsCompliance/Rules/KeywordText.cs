// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// The one normalization every keyword and term comparison uses: the match-type punctuation an export or a person
    /// writes (<c>[word]</c>, <c>"word"</c>, <c>+word</c>), the letter case and the extra spaces are removed, so
    /// <c>[Volunteer]</c>, <c>+volunteer</c> and <c>"Volunteer"</c> are the same word. A rule compares normalized forms,
    /// so the same keyword always gets the same verdict.
    /// </summary>
    internal static class KeywordText
    {
        /// <summary>Normalizes a keyword or a configured term.</summary>
        /// <param name="keyword">The keyword or term. Not null or blank.</param>
        /// <returns>The trimmed, unwrapped, lowercase text with one space between the words.</returns>
        /// <exception cref="ArgumentException">The text is null or blank.</exception>
        internal static string Normalize(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
            {
                throw new ArgumentException("A keyword to normalize is not null or blank.", nameof(keyword));
            }

            return NormalizeTokens(UnwrapMatchType(keyword.Trim()));
        }

        /// <summary>Counts the words of an already normalized keyword.</summary>
        /// <param name="normalized">The normalized keyword, from <see cref="Normalize"/>.</param>
        /// <returns>The number of words, or 0 when the text holds none.</returns>
        /// <exception cref="ArgumentNullException">The text is null.</exception>
        internal static int TokenCount(string normalized)
        {
            if (normalized == null)
            {
                throw new ArgumentNullException(nameof(normalized));
            }

            if (normalized.Length == 0)
            {
                return 0;
            }

            int count = 1;
            for (int i = 0; i < normalized.Length; i++)
            {
                if (normalized[i] == ' ')
                {
                    count++;
                }
            }

            return count;
        }

        private static string NormalizeTokens(string text)
        {
            StringBuilder normalized = new StringBuilder(text.Length);
            bool afterSpace = false;
            for (int i = 0; i < text.Length; i++)
            {
                char current = text[i];
                if (char.IsWhiteSpace(current))
                {
                    afterSpace = normalized.Length > 0;
                    continue;
                }

                bool tokenStart = normalized.Length == 0 || afterSpace;
                if (current == '+' && tokenStart)
                {
                    continue;
                }

                if (afterSpace)
                {
                    normalized.Append(' ');
                    afterSpace = false;
                }

                normalized.Append(char.ToLowerInvariant(current));
            }

            return normalized.ToString();
        }

        private static string UnwrapMatchType(string text)
        {
            if (text.Length < 2)
            {
                return text;
            }

            char first = text[0];
            char last = text[text.Length - 1];
            bool bracketed = first == '[' && last == ']';
            bool quoted = first == '"' && last == '"';
            if (bracketed || quoted)
            {
                return text.Substring(1, text.Length - 2).Trim();
            }

            return text;
        }
    }
}
