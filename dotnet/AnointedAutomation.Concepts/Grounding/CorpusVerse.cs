// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields
using AnointedAutomation.Concepts.Reasoning;

namespace AnointedAutomation.Concepts.ScriptureGrounding
{
    /// <summary>
    /// The stored text of one verse in one edition.
    /// </summary>
    public sealed record CorpusVerse
    {
        /// <summary>
        /// Creates a verse.
        /// </summary>
        /// <param name="editionCode">The edition code.</param>
        /// <param name="reference">The single verse (not a range).</param>
        /// <param name="text">The verse text.</param>
        public CorpusVerse(string editionCode, ScriptureReference reference, string text)
        {
            EditionCode = ReasoningGuard.NotBlank(editionCode, nameof(editionCode));
            if (reference.IsRange)
            {
                throw new System.ArgumentException("A corpus verse is one verse, not a range.", nameof(reference));
            }

            Reference = reference;
            Text = ReasoningGuard.NotBlank(text, nameof(text));
        }

        /// <summary>Gets the edition code.</summary>
        public string EditionCode { get; }

        /// <summary>Gets the verse reference.</summary>
        public ScriptureReference Reference { get; }

        /// <summary>Gets the verse text.</summary>
        public string Text { get; }
    }
}
