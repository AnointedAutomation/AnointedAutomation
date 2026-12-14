// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.GrantKit.Mapping;
using AnointedAutomation.GrantKit.Templates;

namespace AnointedAutomation.GrantKit.Trimming
{
    /// <summary>One run of text: a start position and a length in the string it came from.</summary>
    internal readonly struct TextSpan
    {
        /// <summary>Creates a span.</summary>
        /// <param name="start">The start position, 0 or more.</param>
        /// <param name="length">The length, 0 or more.</param>
        internal TextSpan(int start, int length)
        {
            this.start = start;
            this.length = length;
        }

        /// <summary>The start position.</summary>
        internal int start { get; }

        /// <summary>The length.</summary>
        internal int length { get; }

        /// <summary>The position just after the span.</summary>
        internal int end
        {
            get
            {
                return start + length;
            }
        }
    }

    /// <summary>
    /// Cuts one answer to a word or character limit, at sentence boundaries first and clause boundaries second, and
    /// never inside a word. Text that cannot be cut to the limit comes back unchanged with a
    /// <c>trim-impossible</c> finding, so a run never silently drops meaning.
    /// </summary>
    /// <remarks>
    /// The sentence rules are English only. A sentence ends at <c>.</c>, <c>!</c> or <c>?</c> (then an optional
    /// closing <c>"</c>, <c>'</c> or <c>)</c>) followed by whitespace or the end of the text, except when the token
    /// before the period is one of <c>Mr, Mrs, Ms, Dr, St, Jr, Sr, Inc, Ltd, Co, vs, etc, e.g, i.e, No, U.S</c> or a
    /// single capital letter. A clause ends at <c>;</c>, <c>:</c>, <c>,</c> or a spaced hyphen. A markdown link
    /// <c>[text](url)</c> is never split.
    /// </remarks>
    public static class AnswerTrimmer
    {
        private static readonly string[] Abbreviations = new string[]
        {
            "Mr", "Mrs", "Ms", "Dr", "St", "Jr", "Sr", "Inc", "Ltd", "Co", "vs", "etc", "e.g", "i.e", "No", "U.S",
        };

        /// <summary>
        /// Trims one text to the limit in the options. The result keeps the longest prefix of whole sentences that
        /// fits, then the longest prefix of the next sentence's clauses. The same text and options always give the
        /// same result.
        /// </summary>
        /// <param name="text">The answer text. Not blank.</param>
        /// <param name="options">The limit and the word counting mode. Not null.</param>
        /// <returns>The trimmed text, the removed parts, the counts and, when the text cannot be cut, one finding.</returns>
        /// <exception cref="ArgumentNullException">The text or the options are null.</exception>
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
                throw new ArgumentException("Trimming needs text that is not blank.", nameof(text));
            }

            Limit limit = options.Limit;
            int originalCount = Count(text, limit, options.wordCounting);
            if (originalCount <= limit.max)
            {
                return new TrimResult(
                    text,
                    true,
                    false,
                    originalCount,
                    originalCount,
                    new List<string>().AsReadOnly(),
                    null);
            }

            IReadOnlyList<TextSpan> sentences = SplitSentences(text);
            int kept = 0;
            int keptEnd = 0;
            int keptCount = 0;
            int considered = 0;
            int running = 0;
            for (int i = 0; i < sentences.Count; i++)
            {
                TextSpan span = sentences[i];
                running += Count(text.Substring(considered, span.end - considered), limit, options.wordCounting);
                considered = span.end;
                if (running > limit.max)
                {
                    break;
                }
                kept++;
                keptEnd = span.end;
                keptCount = running;
            }

            int nextIndex = kept;
            int clauseCut = -1;
            if (nextIndex < sentences.Count)
            {
                TextSpan next = sentences[nextIndex];
                string sentenceText = text.Substring(next.start, next.length);
                IReadOnlyList<TextSpan> clauses = SplitClauses(sentenceText);
                int previous = keptEnd;
                int runningClause = 0;
                for (int i = 0; i < clauses.Count; i++)
                {
                    TextSpan clause = clauses[i];
                    if (clause.length == 0)
                    {
                        continue;
                    }
                    int cut = next.start + clause.end;
                    if (cut >= next.end)
                    {
                        break;
                    }
                    runningClause += Count(text.Substring(previous, cut - previous), limit, options.wordCounting);
                    previous = cut;
                    int candidate = keptCount + runningClause + DotLength(limit);
                    if (candidate > limit.max)
                    {
                        break;
                    }
                    clauseCut = cut;
                }
            }

            if (clauseCut >= 0)
            {
                string cutText = text.Substring(0, clauseCut) + ".";
                TextSpan cutSentence = sentences[nextIndex];
                List<string> cutRemoved = new List<string>();
                cutRemoved.Add(text.Substring(clauseCut, cutSentence.end - clauseCut));
                for (int i = nextIndex + 1; i < sentences.Count; i++)
                {
                    cutRemoved.Add(text.Substring(sentences[i].start, sentences[i].length));
                }
                return new TrimResult(
                    cutText,
                    true,
                    true,
                    originalCount,
                    Count(cutText, limit, options.wordCounting),
                    cutRemoved.AsReadOnly(),
                    null);
            }

            if (kept == 0)
            {
                TextSpan first = sentences[0];
                int firstCount = Count(text.Substring(first.start, first.length), limit, options.wordCounting);
                string unit = "words";
                if (limit.unit == LimitUnit.Characters)
                {
                    unit = "characters";
                }
                MappingFinding finding = new MappingFinding(
                    FindingCodes.TrimImpossible,
                    FindingSeverity.Error,
                    "The first sentence alone has " + firstCount.ToString(CultureInfo.InvariantCulture) + " " + unit
                        + ", over the limit of " + limit.max.ToString(CultureInfo.InvariantCulture) + ".",
                    null,
                    null);
                return new TrimResult(
                    text,
                    false,
                    false,
                    originalCount,
                    originalCount,
                    new List<string>().AsReadOnly(),
                    finding);
            }

            string trimmedText = text.Substring(0, keptEnd);
            List<string> removed = new List<string>();
            for (int i = kept; i < sentences.Count; i++)
            {
                removed.Add(text.Substring(sentences[i].start, sentences[i].length));
            }
            return new TrimResult(
                trimmedText,
                true,
                true,
                originalCount,
                Count(trimmedText, limit, options.wordCounting),
                removed.AsReadOnly(),
                null);
        }

        /// <summary>
        /// Splits one text into sentences with a single forward scan. A boundary inside a markdown link is ignored.
        /// </summary>
        /// <param name="text">The text to split. Not null.</param>
        /// <returns>The sentence spans, in order, without the leading whitespace of each sentence.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        internal static IReadOnlyList<TextSpan> SplitSentences(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }
            List<TextSpan> spans = new List<TextSpan>();
            bool[] inLink = MarkLinks(text);
            int start = 0;
            while (start < text.Length && char.IsWhiteSpace(text[start]))
            {
                start++;
            }
            int i = start;
            while (i < text.Length)
            {
                char current = text[i];
                bool candidate = current == '.' || current == '!' || current == '?';
                if (candidate && !inLink[i])
                {
                    int after = i + 1;
                    while (after < text.Length && IsClosing(text[after]))
                    {
                        after++;
                    }
                    bool endsHere = after == text.Length || char.IsWhiteSpace(text[after]);
                    if (endsHere && !IsAbbreviation(text, start, i))
                    {
                        spans.Add(new TextSpan(start, after - start));
                        start = after;
                        while (start < text.Length && char.IsWhiteSpace(text[start]))
                        {
                            start++;
                        }
                        i = start;
                        continue;
                    }
                }
                i++;
            }
            if (start < text.Length)
            {
                spans.Add(new TextSpan(start, text.Length - start));
            }
            return spans.AsReadOnly();
        }

        /// <summary>
        /// Splits one sentence at its clause boundaries: <c>;</c>, <c>:</c>, <c>,</c> and a space, hyphen, space.
        /// A clause span ends where its delimiter starts, so its end is where the text is cut. A delimiter inside a
        /// markdown link is ignored, because a link is atomic. The same text and options always give the same result.
        /// </summary>
        /// <param name="sentence">The sentence to split. Not null.</param>
        /// <returns>The clause spans, in order, without their delimiters.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="sentence"/> is null.</exception>
        internal static IReadOnlyList<TextSpan> SplitClauses(string sentence)
        {
            if (sentence == null)
            {
                throw new ArgumentNullException(nameof(sentence));
            }
            List<TextSpan> spans = new List<TextSpan>();
            bool[] inLink = MarkLinks(sentence);
            int start = 0;
            for (int i = 0; i < sentence.Length; i++)
            {
                char current = sentence[i];
                int cut = -1;
                if (inLink[i])
                {
                    cut = -1;
                }
                else if (current == ';' || current == ':' || current == ',')
                {
                    cut = i;
                }
                else if (current == '-' && i > 0 && i + 1 < sentence.Length
                    && sentence[i - 1] == ' ' && sentence[i + 1] == ' ')
                {
                    cut = i - 1;
                }
                if (cut > start)
                {
                    spans.Add(new TextSpan(start, cut - start));
                    start = i + 1;
                    while (start < sentence.Length && sentence[start] == ' ')
                    {
                        start++;
                    }
                }
            }
            if (start < sentence.Length)
            {
                spans.Add(new TextSpan(start, sentence.Length - start));
            }
            return spans.AsReadOnly();
        }

        private static int Count(string text, Limit limit, WordCounting mode)
        {
            if (limit.unit == LimitUnit.Characters)
            {
                return new StringInfo(text).LengthInTextElements;
            }
            return WordCounter.Count(text, mode);
        }

        private static int DotLength(Limit limit)
        {
            if (limit.unit == LimitUnit.Characters)
            {
                return 1;
            }
            return 0;
        }

        private static bool[] MarkLinks(string text)
        {
            bool[] mask = new bool[text.Length];
            int i = 0;
            while (i < text.Length)
            {
                if (text[i] == '[')
                {
                    int close = text.IndexOf(']', i + 1);
                    bool hasTarget = close > 0 && close + 1 < text.Length && text[close + 1] == '(';
                    if (hasTarget)
                    {
                        int target = text.IndexOf(')', close + 2);
                        if (target > 0)
                        {
                            for (int m = i; m <= target; m++)
                            {
                                mask[m] = true;
                            }
                            i = target + 1;
                            continue;
                        }
                    }
                }
                i++;
            }
            return mask;
        }

        private static bool IsClosing(char value)
        {
            return value == '"' || value == '\'' || value == ')';
        }

        private static bool IsAbbreviation(string text, int sentenceStart, int periodIndex)
        {
            if (text[periodIndex] != '.')
            {
                return false;
            }
            int tokenStart = periodIndex;
            while (tokenStart > sentenceStart)
            {
                char previous = text[tokenStart - 1];
                if (!char.IsLetter(previous) && previous != '.')
                {
                    break;
                }
                tokenStart--;
            }
            string token = text.Substring(tokenStart, periodIndex - tokenStart);
            if (token.Length == 0)
            {
                return false;
            }
            for (int i = 0; i < Abbreviations.Length; i++)
            {
                if (string.Equals(token, Abbreviations[i], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            if (token.Length == 1 && char.IsUpper(token[0]))
            {
                return true;
            }
            return false;
        }
    }
}
