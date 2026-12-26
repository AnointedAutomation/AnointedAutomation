// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields
using System.Collections.Generic;
using System.Text;
using AnointedAutomation.Concepts.Reasoning;
using AnointedAutomation.Concepts.Reasoning.Language.FreeText;

namespace AnointedAutomation.Concepts.ScriptureGrounding
{
    /// <summary>
    /// Keeps an original-language word only when its lemma (NFC, diacritics kept) occurs as a whole word in the cited
    /// verse of the caller's original-language edition.
    /// </summary>
    public static class WordVerifier
    {
        /// <summary>
        /// Checks every word.
        /// </summary>
        /// <param name="corpus">The caller's corpus.</param>
        /// <param name="editionCode">The original-language edition (for example a lemmatized Hebrew or Greek text).</param>
        /// <param name="words">The words the answer reasons from.</param>
        /// <returns>One check per word, in order; <see cref="WordCheck.Kept"/> marks the survivors.</returns>
        public static IReadOnlyList<WordCheck> Verify(IScriptureCorpus corpus, string editionCode, IEnumerable<OriginalLanguageWord> words)
        {
            ReasoningGuard.NotNull(corpus, nameof(corpus));
            ReasoningGuard.NotBlank(editionCode, nameof(editionCode));
            IReadOnlyList<OriginalLanguageWord> list = ReasoningGuard.CopyOf(words, nameof(words));
            List<WordCheck> checks = new List<WordCheck>(list.Count);
            bool loaded = corpus.FindEdition(editionCode) != null;
            foreach (OriginalLanguageWord word in list)
            {
                checks.Add(new WordCheck(word, editionCode, Check(corpus, editionCode, word, loaded)));
            }

            return checks.AsReadOnly();
        }

        private static QuoteStatus Check(IScriptureCorpus corpus, string editionCode, OriginalLanguageWord word, bool loaded)
        {
            if (!loaded)
            {
                return QuoteStatus.EditionUnavailable;
            }

            string? stored = QuoteVerifier.StoredText(corpus, editionCode, word.Reference);
            if (stored == null)
            {
                return QuoteStatus.VerseNotFound;
            }

            string lemma = word.Lemma.Trim().Normalize(NormalizationForm.FormC);
            string text = QuoteVerifier.Normalize(stored);
            return lemma.Length > 0 && QuoteVerifier.ContainsWholeWords(text, lemma) ? QuoteStatus.Verified : QuoteStatus.WordingMismatch;
        }
    }
}
