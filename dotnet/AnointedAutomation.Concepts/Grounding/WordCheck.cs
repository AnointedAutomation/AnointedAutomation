// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields
using AnointedAutomation.Concepts.Reasoning.Language.FreeText;

namespace AnointedAutomation.Concepts.ScriptureGrounding
{
    /// <summary>
    /// The result of checking one original-language word against its cited verse.
    /// </summary>
    public sealed record WordCheck
    {
        /// <summary>
        /// Creates a check.
        /// </summary>
        /// <param name="word">The word as the model gave it.</param>
        /// <param name="editionCode">The original-language edition checked.</param>
        /// <param name="status">Verified when the lemma occurs in the cited verse; otherwise why not.</param>
        public WordCheck(OriginalLanguageWord word, string editionCode, QuoteStatus status)
        {
            Word = word;
            EditionCode = editionCode;
            Status = status;
        }

        /// <summary>Gets the edition checked.</summary>
        public string EditionCode { get; }

        /// <summary>Gets whether the word is kept (its lemma occurs in the cited verse).</summary>
        public bool Kept => Status == QuoteStatus.Verified;

        /// <summary>Gets the outcome.</summary>
        public QuoteStatus Status { get; }

        /// <summary>Gets the word.</summary>
        public OriginalLanguageWord Word { get; }
    }
}
