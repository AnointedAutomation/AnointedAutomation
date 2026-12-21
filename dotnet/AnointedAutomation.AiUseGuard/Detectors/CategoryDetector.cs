// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>
    /// Finds the whole sentence or the whole paragraph that carries a sensitive category, as its pack defines it. A
    /// pastoral visit, a confession or a medical note is sensitive without holding a single identifier, so the guard
    /// masks the unit the note lives in: <c>Pastoral visit on Tuesday: Mary asked for prayer.</c> becomes one masked
    /// sentence and the name inside it goes with it. A pack whose action is <see cref="CategoryAction.Block"/> reports a
    /// blocking detection, so the engine refuses the prompt instead of masking it.
    /// </summary>
    public sealed class CategoryDetector : IDetector
    {
        private readonly CategoryPack _pack;

        /// <summary>Creates the detector for one pack.</summary>
        /// <param name="pack">The category, its phrases and patterns, its threshold and its action. Not null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="pack"/> is null.</exception>
        public CategoryDetector(CategoryPack pack)
        {
            if (pack == null)
            {
                throw new ArgumentNullException(nameof(pack));
            }

            _pack = pack;
        }

        /// <summary>The id <c>category.&lt;category&gt;</c>, so an audit entry names the pack that matched.</summary>
        public string Id { get { return "category." + _pack.Category; } }

        /// <summary>
        /// The category the pack reports: a pastoral note for <c>pastoral-care</c>, a counseling note for
        /// <c>counseling</c> and an application-defined category for every other pack.
        /// </summary>
        public RedactionCategory category { get { return _pack.mappedCategory; } }

        /// <summary>
        /// <see cref="SensitiveContentAction.Block"/> when the pack's action is <see cref="CategoryAction.Block"/>,
        /// otherwise <see cref="SensitiveContentAction.Mask"/>, so the engine knows a match refuses the prompt.
        /// </summary>
        public SensitiveContentAction action
        {
            get
            {
                if (_pack.action == CategoryAction.Block)
                {
                    return SensitiveContentAction.Block;
                }

                return SensitiveContentAction.Mask;
            }
        }

        /// <summary>The pack's action: mask the sentence, mask the paragraph or block.</summary>
        public CategoryAction Action { get { return _pack.action; } }

        /// <summary>
        /// The pack's weight on the one strictness scale of the guard: 100 for <see cref="CategoryAction.Block"/>, 40
        /// for <see cref="CategoryAction.MaskParagraph"/> and 30 for <see cref="CategoryAction.MaskSentence"/>.
        /// </summary>
        /// <exception cref="InvalidOperationException">The pack carries <see cref="CategoryAction.Unknown"/>.</exception>
        public int Strictness
        {
            get
            {
                switch (_pack.action)
                {
                    case CategoryAction.Block:
                        return 100;
                    case CategoryAction.MaskParagraph:
                        return 40;
                    case CategoryAction.MaskSentence:
                        return 30;
                    case CategoryAction.Unknown:
                    default:
                        throw new InvalidOperationException(
                            "A category pack carries the action MaskSentence, MaskParagraph or Block, never Unknown.");
                }
            }
        }

        /// <summary>Finds every unit of text that holds enough of the pack's phrases and patterns.</summary>
        /// <param name="text">The prompt. Not null.</param>
        /// <returns>One detection per unit that meets the threshold, in document order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        public IReadOnlyList<Detection> Detect(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            bool byParagraph = _pack.action == CategoryAction.MaskParagraph;
            List<UnitSpan> units = byParagraph ? ParagraphSpans(text) : SentenceSpans(text);
            List<Detection> matches = new List<Detection>();
            for (int i = 0; i < units.Count; i++)
            {
                UnitSpan unit = units[i];
                string body = text.Substring(unit.start, unit.length);
                int hits = CountHits(body);
                if (hits < _pack.minHits)
                {
                    continue;
                }

                matches.Add(new Detection(
                    Id,
                    category,
                    unit.start,
                    unit.length,
                    body,
                    Confidence(hits)));
            }

            return matches.AsReadOnly();
        }

        /// <summary>Counts every phrase occurrence and every pattern match inside one unit.</summary>
        /// <param name="body">The unit text.</param>
        /// <returns>The number of hits.</returns>
        private int CountHits(string body)
        {
            int hits = 0;
            IReadOnlyList<string> phrases = _pack.Phrases;
            for (int i = 0; i < phrases.Count; i++)
            {
                hits += CountWholeWord(body, phrases[i]);
            }

            IReadOnlyList<System.Text.RegularExpressions.Regex> patterns = _pack.Patterns;
            for (int i = 0; i < patterns.Count; i++)
            {
                hits += patterns[i].Matches(body).Count;
            }

            return hits;
        }

        /// <summary>Counts the whole-word, case-insensitive occurrences of one phrase.</summary>
        /// <param name="text">The unit text.</param>
        /// <param name="phrase">The phrase to find.</param>
        /// <returns>The number of occurrences.</returns>
        private static int CountWholeWord(string text, string phrase)
        {
            int count = 0;
            int index = text.IndexOf(phrase, 0, StringComparison.OrdinalIgnoreCase);
            while (index >= 0)
            {
                if (IsWholeWord(text, index, phrase.Length))
                {
                    count++;
                }

                index = text.IndexOf(phrase, index + 1, StringComparison.OrdinalIgnoreCase);
            }

            return count;
        }

        /// <summary>Tells whether a hit stands alone, with no letter or digit on either side.</summary>
        /// <param name="text">The unit text.</param>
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

        /// <summary>Tells whether a character continues a word.</summary>
        /// <param name="value">The character.</param>
        /// <returns>True for a letter, a digit or an underscore.</returns>
        private static bool IsWordChar(char value)
        {
            return char.IsLetterOrDigit(value) || value == '_';
        }

        /// <summary>The confidence of a unit, so a caller can drop the weaker guesses: 0.5 plus 0.1 for each hit, at most 1.0.</summary>
        /// <param name="hits">The number of hits in the unit.</param>
        /// <returns>The confidence from 0 to 1.</returns>
        private static double Confidence(int hits)
        {
            double confidence = 0.5 + (0.1 * hits);
            if (confidence > 1.0)
            {
                return 1.0;
            }

            return confidence;
        }

        /// <summary>
        /// Splits the text into sentences: a sentence ends after <c>.</c>, <c>!</c> or <c>?</c> that white space or the
        /// end of the text follows. A stop that any other character follows is part of a word, so the stop inside
        /// <c>mary@example.org</c> or <c>3.5</c>, and two stops in a row as in <c>Really?!</c>, never cut a sentence in
        /// two.
        /// </summary>
        /// <param name="text">The prompt.</param>
        /// <returns>The sentence spans, without their surrounding white space.</returns>
        private static List<UnitSpan> SentenceSpans(string text)
        {
            List<UnitSpan> units = new List<UnitSpan>();
            int index = 0;
            while (index < text.Length)
            {
                index = SkipLeadingWhitespace(text, index);
                if (index >= text.Length)
                {
                    break;
                }

                int start = index;
                index = FindSentenceEnd(text, index);
                int end = TrimTrailingWhitespace(text, start, index);
                if (end > start)
                {
                    units.Add(new UnitSpan(start, end - start));
                }
            }

            return units;
        }

        /// <summary>Advances past leading white space and returns the new offset.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="index">The current offset.</param>
        /// <returns>The first non-space offset, or the text length.</returns>
        private static int SkipLeadingWhitespace(string text, int index)
        {
            while (index < text.Length && char.IsWhiteSpace(text[index]))
            {
                index++;
            }

            return index;
        }

        /// <summary>Finds the end of the sentence that starts at the given offset.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="index">The first character of the sentence.</param>
        /// <returns>The offset just past the sentence's final stop, or the text length.</returns>
        private static int FindSentenceEnd(string text, int index)
        {
            while (index < text.Length)
            {
                char current = text[index];
                index++;
                if (IsSentenceStop(current)
                    && (index >= text.Length || char.IsWhiteSpace(text[index])))
                {
                    break;
                }
            }

            return index;
        }

        /// <summary>Tells whether a character ends a sentence.</summary>
        /// <param name="value">The character.</param>
        /// <returns>True for a period, an exclamation mark or a question mark.</returns>
        private static bool IsSentenceStop(char value)
        {
            return value == '.' || value == '!' || value == '?';
        }

        /// <summary>Trims trailing white space from a span and returns its exclusive end.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="start">The first character of the span.</param>
        /// <param name="end">The exclusive end before trimming.</param>
        /// <returns>The trimmed exclusive end.</returns>
        private static int TrimTrailingWhitespace(string text, int start, int end)
        {
            while (end > start && char.IsWhiteSpace(text[end - 1]))
            {
                end--;
            }

            return end;
        }

        /// <summary>
        /// Splits the text into paragraphs: a paragraph is a run of lines with no blank line between them, and a blank
        /// line (a line with white space only) ends it. A span starts at the first non-space character of its first line
        /// and ends before the white space that follows its last line.
        /// </summary>
        /// <param name="text">The prompt.</param>
        /// <returns>The paragraph spans.</returns>
        private static List<UnitSpan> ParagraphSpans(string text)
        {
            List<UnitSpan> units = new List<UnitSpan>();
            int index = 0;
            int paragraphStart = -1;
            int paragraphEnd = -1;
            while (index < text.Length)
            {
                int lineStart = index;
                int lineEnd = lineStart;
                while (lineEnd < text.Length && text[lineEnd] != '\n')
                {
                    lineEnd++;
                }

                if (IsBlankLine(text, lineStart, lineEnd))
                {
                    FlushParagraph(units, ref paragraphStart, ref paragraphEnd);
                }
                else
                {
                    StartOrExtendParagraph(ref paragraphStart, ref paragraphEnd, lineStart, lineEnd, text);
                }

                index = lineEnd + 1;
            }

            if (paragraphStart >= 0)
            {
                units.Add(new UnitSpan(paragraphStart, paragraphEnd - paragraphStart));
            }

            return units;
        }

        /// <summary>Tells whether a line holds white space only.</summary>
        /// <param name="text">The prompt.</param>
        /// <param name="lineStart">The first offset of the line.</param>
        /// <param name="lineEnd">The exclusive end of the line.</param>
        /// <returns>True when every character on the line is white space.</returns>
        private static bool IsBlankLine(string text, int lineStart, int lineEnd)
        {
            for (int position = lineStart; position < lineEnd; position++)
            {
                if (!char.IsWhiteSpace(text[position]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Flushes a finished paragraph into the unit list.</summary>
        /// <param name="units">The unit list.</param>
        /// <param name="paragraphStart">The paragraph start, or -1 when none is open.</param>
        /// <param name="paragraphEnd">The paragraph end.</param>
        private static void FlushParagraph(List<UnitSpan> units, ref int paragraphStart, ref int paragraphEnd)
        {
            if (paragraphStart >= 0)
            {
                units.Add(new UnitSpan(paragraphStart, paragraphEnd - paragraphStart));
                paragraphStart = -1;
                paragraphEnd = -1;
            }
        }

        /// <summary>Opens or extends the current paragraph with one non-blank line.</summary>
        /// <param name="paragraphStart">The paragraph start, or -1 when none is open.</param>
        /// <param name="paragraphEnd">The paragraph end.</param>
        /// <param name="lineStart">The first offset of the line.</param>
        /// <param name="lineEnd">The exclusive end of the line.</param>
        /// <param name="text">The prompt.</param>
        private static void StartOrExtendParagraph(ref int paragraphStart, ref int paragraphEnd, int lineStart, int lineEnd, string text)
        {
            if (paragraphStart < 0)
            {
                int first = lineStart;
                while (first < lineEnd && char.IsWhiteSpace(text[first]))
                {
                    first++;
                }

                paragraphStart = first;
            }

            paragraphEnd = lineEnd;
            while (paragraphEnd > paragraphStart && char.IsWhiteSpace(text[paragraphEnd - 1]))
            {
                paragraphEnd--;
            }
        }

        /// <summary>One unit of text the pack can match: its first offset and its length in characters.</summary>
        private sealed class UnitSpan
        {

            /// <summary>The length of the unit in characters.</summary>
            internal int length;

            /// <summary>The first offset of the unit.</summary>
            internal int start;
            /// <summary>Creates a span.</summary>
            /// <param name="start">The first offset of the unit.</param>
            /// <param name="length">The length of the unit in characters.</param>
            internal UnitSpan(int start, int length)
            {
                this.start = start;
                this.length = length;
            }
        }
    }
}
