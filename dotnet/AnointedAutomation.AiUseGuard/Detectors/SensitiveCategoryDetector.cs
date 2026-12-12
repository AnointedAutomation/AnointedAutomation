// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>
    /// Finds a sentence that carries a sensitive category. One keyword marks the whole sentence, because the sensitive
    /// part is the note and not the two words that name it: <c>Pastoral visit on Tuesday: Mary asked for prayer.</c>
    /// becomes one masked sentence, and the name inside it goes with it.
    /// </summary>
    public sealed class SensitiveCategoryDetector : IPiiDetector
    {
        private readonly SensitiveCategoryPack _pack;

        /// <summary>Creates the detector.</summary>
        /// <param name="pack">The words that mark the category. Not null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="pack"/> is null.</exception>
        public SensitiveCategoryDetector(SensitiveCategoryPack pack)
        {
            if (pack == null)
            {
                throw new ArgumentNullException(nameof(pack));
            }

            _pack = pack;
        }

        /// <summary>The id of the pack, so an audit entry names the category that matched.</summary>
        public string Id { get { return _pack.Id; } }

        /// <summary>The category the pack stands for.</summary>
        public RedactionCategory category { get { return _pack.category; } }

        /// <summary>Finds every sentence that carries one of the pack's keywords.</summary>
        /// <param name="text">The prompt. Not null.</param>
        /// <returns>One match per distinct sentence, in document order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        public IReadOnlyList<RedactionMatch> Detect(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            List<RedactionMatch> matches = new List<RedactionMatch>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < _pack.Keywords.Count; i++)
            {
                string keyword = _pack.Keywords[i];
                int index = text.IndexOf(keyword, StringComparison.OrdinalIgnoreCase);
                while (index >= 0)
                {
                    int start = SentenceStart(text, index);
                    int end = SentenceEnd(text, index + keyword.Length);
                    if (end > start)
                    {
                        string value = text.Substring(start, end - start);
                        string key = start + ":" + end;
                        if (seen.Add(key))
                        {
                            matches.Add(new RedactionMatch(Id, category, start, end - start, value));
                        }
                    }

                    index = text.IndexOf(keyword, index + keyword.Length, StringComparison.OrdinalIgnoreCase);
                }
            }

            return matches.AsReadOnly();
        }

        /// <summary>Finds where the sentence that holds an offset starts, after its leading spaces.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="index">The offset to walk back from.</param>
        /// <returns>The 0-based start of the sentence.</returns>
        private static int SentenceStart(string text, int index)
        {
            int start = index;
            while (start > 0)
            {
                char previous = text[start - 1];
                if (previous == '.' || previous == '!' || previous == '?' || previous == '\n')
                {
                    break;
                }

                start--;
            }

            while (start < text.Length && char.IsWhiteSpace(text[start]))
            {
                start++;
            }

            return start;
        }

        /// <summary>Finds where the sentence that holds an offset ends, before its trailing spaces.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="index">The offset to walk forward from.</param>
        /// <returns>The exclusive end of the sentence, without the line break.</returns>
        private static int SentenceEnd(string text, int index)
        {
            int end = index;
            while (end < text.Length)
            {
                char current = text[end];
                if (current == '\n')
                {
                    break;
                }

                end++;
                if (current == '.' || current == '!' || current == '?')
                {
                    break;
                }
            }

            while (end > 0 && char.IsWhiteSpace(text[end - 1]))
            {
                end--;
            }

            return end;
        }
    }
}
