// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;

namespace AnointedAutomation.GrantKit.Trimming
{
    /// <summary>
    /// Cuts an answer to a word or character limit at sentence boundaries first and clause boundaries second, never
    /// mid-word, and reports exactly what it removed. The rules are English only.
    /// <para>
    /// A sentence ends at <c>.</c>, <c>!</c> or <c>?</c>, optionally followed by <c>"</c>, <c>'</c> or <c>)</c>, and
    /// then whitespace or the end of the text. A period after an abbreviation (Mr, Mrs, Ms, Dr, St, Jr, Sr, Inc, Ltd,
    /// Co, vs, etc, e.g, i.e, No, U.S) or after a single capital letter does not end a sentence. A markdown link
    /// <c>[text](url)</c> is never split. Clause boundaries are <c>;</c>, <c>:</c>, <c>,</c> and <c> - </c>; a clause cut
    /// ends the text with the clause text and a <c>.</c>.
    /// </para>
    /// <para>
    /// When even the first sentence is longer than the limit the result does not fit: the text is returned unchanged
    /// and the finding says so. Nothing is ever cut mid-sentence.
    /// </para>
    /// </summary>
    public static class AnswerTrimmer
    {
        private static readonly string[] Abbreviations =
            { "Mr", "Mrs", "Ms", "Dr", "St", "Jr", "Sr", "Inc", "Ltd", "Co", "vs", "etc", "e.g", "i.e", "No", "U.S" };

        /// <summary>Cuts text to a limit.</summary>
        /// <param name="text">The text to cut. Not null or blank.</param>
        /// <param name="options">The limit and the word-counting rule. Not null.</param>
        /// <returns>The text that fits, the text removed and whether anything was removed.</returns>
        /// <exception cref="ArgumentNullException">The text or the options is null.</exception>
        /// <exception cref="ArgumentException">The text is blank.</exception>
        public static TrimResult Trim(string text, TrimOptions options)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("An answer has text to trim.", nameof(text));
            }
            Limit limit = options.Limit;
            int originalCount = Count(text, limit.unit, options.wordCounting);
            if (originalCount <= limit.count)
            {
                return new TrimResult(text, true, false, originalCount, originalCount, new List<string>(), null);
            }
            IReadOnlyList<TextSpan> sentences = SplitSentences(text);
            for (int keep = sentences.Count - 1; keep >= 1; keep--)
            {
                int end = sentences[keep - 1].start + sentences[keep - 1].length;
                string candidate = text.Substring(0, end).TrimEnd();
                if (Count(candidate, limit.unit, options.wordCounting) <= limit.count)
                {
                    return new TrimResult(
                        candidate,
                        true,
                        true,
                        originalCount,
                        Count(candidate, limit.unit, options.wordCounting),
                        RemovedSentences(text, sentences, keep),
                        null);
                }
            }
            TextSpan first = sentences[0];
            string firstText = text.Substring(first.start, first.length);
            IReadOnlyList<TextSpan> clauses = SplitClauses(firstText);
            for (int keep = clauses.Count - 1; keep >= 1; keep--)
            {
                int end = clauses[keep - 1].start + clauses[keep - 1].length;
                string candidate = firstText.Substring(0, end).TrimEnd() + ".";
                int count = Count(candidate, limit.unit, options.wordCounting);
                if (count <= limit.count)
                {
                    List<string> removed = new List<string>();
                    int cut = first.start + end;
                    removed.Add(text.Substring(cut));
                    return new TrimResult(candidate, true, true, originalCount, count, removed, null);
                }
            }
            int firstCount = Count(firstText, limit.unit, options.wordCounting);
            MappingFinding finding = new MappingFinding(
                FindingCodes.TrimImpossible,
                FindingSeverity.Error,
                "The first sentence alone has "
                + firstCount.ToString(CultureInfo.InvariantCulture)
                + " "
                + UnitText(limit.unit)
                + ", over the limit of "
                + limit.count.ToString(CultureInfo.InvariantCulture)
                + ".",
                null,
                null);
            return new TrimResult(text, false, false, originalCount, originalCount, new List<string>(), finding);
        }

        /// <summary>Splits a text into sentences.</summary>
        /// <param name="text">The text to split. Not null.</param>
        /// <returns>The sentence spans, in order.</returns>
        /// <exception cref="ArgumentNullException">The text is null.</exception>
        internal static IReadOnlyList<TextSpan> SplitSentences(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }
            List<TextSpan> spans = new List<TextSpan>();
            int start = 0;
            int position = 0;
            while (position < text.Length)
            {
                char c = text[position];
                if (c == '[')
                {
                    int linkEnd = LinkEnd(text, position);
                    if (linkEnd > position)
                    {
                        position = linkEnd;
                        continue;
                    }
                }
                if (c != '.' && c != '!' && c != '?')
                {
                    position++;
                    continue;
                }
                int end = position + 1;
                while (end < text.Length && (text[end] == '"' || text[end] == '\'' || text[end] == ')'))
                {
                    end++;
                }
                if (end < text.Length && !char.IsWhiteSpace(text[end]))
                {
                    position++;
                    continue;
                }
                if (c == '.' && IsAbbreviationEnd(text, position))
                {
                    position++;
                    continue;
                }
                spans.Add(new TextSpan(start, end - start));
                start = end;
                while (start < text.Length && char.IsWhiteSpace(text[start]))
                {
                    start++;
                }
                position = start;
            }
            if (start < text.Length)
            {
                int end = text.Length;
                while (end > start && char.IsWhiteSpace(text[end - 1]))
                {
                    end--;
                }
                if (end > start)
                {
                    spans.Add(new TextSpan(start, end - start));
                }
            }
            return spans;
        }

        /// <summary>Splits a sentence into clauses at <c>;</c>, <c>:</c>, <c>,</c> and <c> - </c>.</summary>
        /// <param name="sentence">The sentence to split. Not null.</param>
        /// <returns>The clause spans, in order, without their delimiters.</returns>
        /// <exception cref="ArgumentNullException">The sentence is null.</exception>
        internal static IReadOnlyList<TextSpan> SplitClauses(string sentence)
        {
            if (sentence == null)
            {
                throw new ArgumentNullException(nameof(sentence));
            }
            List<TextSpan> spans = new List<TextSpan>();
            int start = 0;
            int position = 0;
            while (position < sentence.Length)
            {
                char c = sentence[position];
                bool boundary = c == ';' || c == ':' || c == ',';
                int width = 1;
                if (!boundary
                    && c == ' '
                    && position + 2 < sentence.Length
                    && sentence[position + 1] == '-'
                    && sentence[position + 2] == ' ')
                {
                    boundary = true;
                    width = 3;
                }
                if (!boundary)
                {
                    position++;
                    continue;
                }
                int end = position;
                while (end > start && char.IsWhiteSpace(sentence[end - 1]))
                {
                    end--;
                }
                if (end > start)
                {
                    spans.Add(new TextSpan(start, end - start));
                }
                position = position + width;
                start = position;
                while (start < sentence.Length && char.IsWhiteSpace(sentence[start]))
                {
                    start++;
                }
                position = start;
            }
            int tail = sentence.Length;
            while (tail > start && char.IsWhiteSpace(sentence[tail - 1]))
            {
                tail--;
            }
            if (tail > start)
            {
                spans.Add(new TextSpan(start, tail - start));
            }
            return spans;
        }

        private static List<string> RemovedSentences(string text, IReadOnlyList<TextSpan> sentences, int keep)
        {
            List<string> removed = new List<string>();
            for (int i = keep; i < sentences.Count; i++)
            {
                TextSpan span = sentences[i];
                removed.Add(text.Substring(span.start, span.length));
            }
            return removed;
        }

        private static int Count(string text, LimitUnit unit, WordCounting wordCounting)
        {
            if (unit == LimitUnit.Words)
            {
                return WordCounter.Count(text, wordCounting);
            }
            return new StringInfo(text).LengthInTextElements;
        }

        private static string UnitText(LimitUnit unit)
        {
            if (unit == LimitUnit.Words)
            {
                return "words";
            }
            return "characters";
        }

        private static int LinkEnd(string text, int start)
        {
            int close = text.IndexOf(']', start);
            if (close < 0 || close + 1 >= text.Length || text[close + 1] != '(')
            {
                return -1;
            }
            int end = text.IndexOf(')', close + 2);
            if (end < 0)
            {
                return -1;
            }
            return end + 1;
        }

        private static bool IsAbbreviationEnd(string text, int period)
        {
            int start = period;
            while (start > 0 && !char.IsWhiteSpace(text[start - 1]) && text[start - 1] != '(' && text[start - 1] != '"')
            {
                start--;
            }
            string token = text.Substring(start, period - start);
            if (token.Length == 1 && char.IsUpper(token[0]))
            {
                return true;
            }
            for (int i = 0; i < Abbreviations.Length; i++)
            {
                if (string.Equals(Abbreviations[i], token, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
