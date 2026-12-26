// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields
using System.Collections.Generic;
using System.Text;
using AnointedAutomation.Concepts.Reasoning;

namespace AnointedAutomation.Concepts.ScriptureGrounding
{
    /// <summary>
    /// Checks quoted words against the caller's corpus. Text is compared after Unicode NFC, collapsing whitespace and
    /// mapping curly quotes to straight ones; nothing else is forgiven. Never falls back to another edition.
    /// </summary>
    public static class QuoteVerifier
    {
        /// <summary>
        /// Verifies a quotation.
        /// </summary>
        /// <param name="corpus">The caller's corpus.</param>
        /// <param name="editionCode">The edition the quote claims.</param>
        /// <param name="reference">The verse or range the quote claims.</param>
        /// <param name="quote">The quoted words.</param>
        /// <returns>The check, with the full stored text whenever the verse exists.</returns>
        public static QuoteCheck Verify(IScriptureCorpus corpus, string editionCode, ScriptureReference reference, string quote)
        {
            ReasoningGuard.NotNull(corpus, nameof(corpus));
            ReasoningGuard.NotBlank(editionCode, nameof(editionCode));
            ReasoningGuard.NotBlank(quote, nameof(quote));
            CorpusEdition? edition = corpus.FindEdition(editionCode);
            if (edition == null)
            {
                return new QuoteCheck(editionCode, reference, quote, QuoteStatus.EditionUnavailable, null, null);
            }

            string? stored = StoredText(corpus, editionCode, reference);
            if (stored == null)
            {
                return new QuoteCheck(editionCode, reference, quote, QuoteStatus.VerseNotFound, edition, null);
            }

            string text = Normalize(stored);
            string wanted = Normalize(quote);
            QuoteStatus status = QuoteStatus.WordingMismatch;
            if (text.Equals(wanted, System.StringComparison.Ordinal))
            {
                status = QuoteStatus.Verified;
            }
            else if (ContainsWholeWords(text, wanted))
            {
                status = QuoteStatus.VerifiedPartial;
            }
            return new QuoteCheck(editionCode, reference, quote, status, edition, stored);
        }

        /// <summary>
        /// Whether <paramref name="wanted"/> occurs in <paramref name="text"/> with no letter, digit or mark joined to
        /// either end, so it is a contiguous run of whole words.
        /// </summary>
        internal static bool ContainsWholeWords(string text, string wanted)
        {
            int start = text.IndexOf(wanted, System.StringComparison.Ordinal);
            while (start >= 0)
            {
                int end = start + wanted.Length;
                bool leftOpen = start == 0 || !IsWordChar(text[start - 1]) || !IsWordChar(wanted[0]);
                bool rightOpen = end == text.Length || !IsWordChar(text[end]) || !IsWordChar(wanted[wanted.Length - 1]);
                if (leftOpen && rightOpen)
                {
                    return true;
                }

                start = text.IndexOf(wanted, start + 1, System.StringComparison.Ordinal);
            }

            return false;
        }

        /// <summary>
        /// NFC, curly quotes to straight, whitespace collapsed to single spaces and trimmed.
        /// </summary>
        internal static string Normalize(string value)
        {
            string composed = value.Normalize(NormalizationForm.FormC);
            StringBuilder builder = new StringBuilder(composed.Length);
            bool space = false;
            foreach (char c in composed)
            {
                if (char.IsWhiteSpace(c))
                {
                    space = builder.Length > 0;
                    continue;
                }

                if (space)
                {
                    builder.Append(' ');
                    space = false;
                }

                builder.Append(StraightQuote(c));
            }

            return builder.ToString();
        }

        /// <summary>
        /// The stored text of every verse of the reference joined by spaces, or null when any verse is missing.
        /// </summary>
        internal static string? StoredText(IScriptureCorpus corpus, string editionCode, ScriptureReference reference)
        {
            IReadOnlyList<CorpusVerse> verses = ReasoningGuard.NotNull(corpus.FindVerses(editionCode, reference), "verses");
            int expected = reference.IsRange ? reference.EndVerse - reference.Verse + 1 : 1;
            if (verses.Count != expected)
            {
                return null;
            }

            List<string> parts = new List<string>();
            for (int i = 0; i < verses.Count; i++)
            {
                CorpusVerse verse = verses[i];
                if (!verse.EditionCode.Equals(editionCode, System.StringComparison.Ordinal)
                    || verse.Reference.Book != reference.Book
                    || verse.Reference.Chapter != reference.Chapter
                    || verse.Reference.Verse != reference.Verse + i)
                {
                    return null;
                }

                parts.Add(verse.Text);
            }

            return string.Join(" ", parts);
        }

        private static bool IsWordChar(char c)
        {
            System.Globalization.UnicodeCategory category = char.GetUnicodeCategory(c);
            return char.IsLetterOrDigit(c)
                || category == System.Globalization.UnicodeCategory.NonSpacingMark
                || category == System.Globalization.UnicodeCategory.SpacingCombiningMark;
        }

        private static char StraightQuote(char c)
        {
            switch (c)
            {
                case '\u2018':
                case '\u2019':
                case '\u201A':
                case '\u201B':
                    return '\'';
                case '\u201C':
                case '\u201D':
                case '\u201E':
                case '\u201F':
                    return '"';
                default:
                    return c;
            }
        }
    }
}
