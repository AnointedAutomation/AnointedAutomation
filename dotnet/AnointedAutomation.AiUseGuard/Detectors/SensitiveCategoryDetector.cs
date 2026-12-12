// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>
    /// Finds a sentence that carries a sensitive category. One keyword marks the whole sentence, because the sensitive
    /// part is the note and not the two words that name it: <c>Pastoral visit on Tuesday: Mary asked for prayer.</c>
    /// becomes one masked sentence, and the name inside it goes with it. A phrase must be a whole word, and a pack with
    /// a threshold above one masks only a sentence that holds that many phrases.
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

        /// <summary>Whether a match masks the sentence or refuses the prompt.</summary>
        public SensitiveContentAction action { get { return _pack.action; } }

        /// <summary>Finds every sentence that carries enough of the pack's keywords.</summary>
        /// <param name="text">The prompt. Not null.</param>
        /// <returns>One match per distinct sentence that meets the threshold, in document order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        public IReadOnlyList<RedactionMatch> Detect(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            List<SentenceSpan> spans = new List<SentenceSpan>();
            Dictionary<string, SentenceSpan> byKey = new Dictionary<string, SentenceSpan>(StringComparer.Ordinal);
            for (int i = 0; i < _pack.Keywords.Count; i++)
            {
                string keyword = _pack.Keywords[i];
                int index = FindKeyword(text, keyword, 0);
                while (index >= 0)
                {
                    int start = SentenceStart(text, index);
                    int end = SentenceEnd(text, index + keyword.Length);
                    if (end > start)
                    {
                        SentenceSpan? span;
                        if (byKey.TryGetValue(start + ":" + end, out span))
                        {
                            span.hits++;
                        }
                        else
                        {
                            SentenceSpan created = new SentenceSpan(start, end);
                            created.hits = 1;
                            byKey.Add(created.key, created);
                            spans.Add(created);
                        }
                    }

                    index = FindKeyword(text, keyword, index + 1);
                }
            }

            spans.Sort(CompareSpans);
            List<RedactionMatch> matches = new List<RedactionMatch>();
            for (int i = 0; i < spans.Count; i++)
            {
                SentenceSpan span = spans[i];
                if (span.hits < _pack.minHits)
                {
                    continue;
                }

                matches.Add(new RedactionMatch(
                    Id,
                    category,
                    span.start,
                    span.end - span.start,
                    text.Substring(span.start, span.end - span.start)));
            }

            return matches.AsReadOnly();
        }

        /// <summary>Finds a keyword at or after an offset, accepting only a whole-word hit.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="keyword">The phrase to find.</param>
        /// <param name="startIndex">The offset to start at.</param>
        /// <returns>The offset of the hit, or -1 for none.</returns>
        private static int FindKeyword(string text, string keyword, int startIndex)
        {
            int index = text.IndexOf(keyword, startIndex, StringComparison.OrdinalIgnoreCase);
            while (index >= 0)
            {
                if (IsWholeWord(text, index, keyword.Length))
                {
                    return index;
                }

                index = text.IndexOf(keyword, index + 1, StringComparison.OrdinalIgnoreCase);
            }

            return -1;
        }

        /// <summary>Tells whether a hit stands alone, with no letter or digit on either side.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="index">The offset of the hit.</param>
        /// <param name="length">The length of the phrase.</param>
        /// <returns>False when the phrase is part of a longer word.</returns>
        private static bool IsWholeWord(string text, int index, int length)
        {
            if (index > 0 && IsWordChar(text[index - 1]))
            {
                return false;
            }

            int after = index + length;
            return after >= text.Length || !IsWordChar(text[after]);
        }

        /// <summary>
        /// Tells whether a full stop ends a sentence. A stop that a letter or a digit follows is part of a word, so the
        /// stop inside <c>mary@example.org</c> or <c>3.5</c> does not cut the sentence and leave the rest of the value
        /// outside the mask.
        /// </summary>
        /// <param name="text">The prompt.</param>
        /// <param name="index">The offset of the stop.</param>
        /// <returns>True when the stop is followed by nothing or by white space.</returns>
        private static bool Terminates(string text, int index)
        {
            int after = index + 1;
            return after >= text.Length || char.IsWhiteSpace(text[after]);
        }

        /// <summary>Tells whether a character continues a word.</summary>
        /// <param name="value">The character.</param>
        /// <returns>True for a letter, a digit or an underscore.</returns>
        private static bool IsWordChar(char value)
        {
            return char.IsLetterOrDigit(value) || value == '_';
        }

        /// <summary>Orders the spans by their start, so the matches follow the document.</summary>
        /// <param name="left">The first span.</param>
        /// <param name="right">The second span.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        private static int CompareSpans(SentenceSpan left, SentenceSpan right)
        {
            return left.start.CompareTo(right.start);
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
                if (previous == '\n')
                {
                    break;
                }
                if (previous == '!' || previous == '?')
                {
                    break;
                }
                if (previous == '.' && Terminates(text, start - 1))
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
                if (current == '!' || current == '?')
                {
                    break;
                }
                if (current == '.' && Terminates(text, end - 1))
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

        /// <summary>One sentence a keyword was found in, with the number of keywords it holds.</summary>
        private sealed class SentenceSpan
        {
            /// <summary>Creates a span with no hit counted yet.</summary>
            /// <param name="start">The first offset of the sentence.</param>
            /// <param name="end">The exclusive end of the sentence.</param>
            internal SentenceSpan(int start, int end)
            {
                this.start = start;
                this.end = end;
                key = start + ":" + end;
            }

            /// <summary>The first offset of the sentence.</summary>
            internal int start;

            /// <summary>The exclusive end of the sentence.</summary>
            internal int end;

            /// <summary>How many keyword occurrences the sentence holds.</summary>
            internal int hits;

            /// <summary>The start and end as one dictionary key.</summary>
            internal string key;
        }
    }
}
