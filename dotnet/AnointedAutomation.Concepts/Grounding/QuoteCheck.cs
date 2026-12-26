// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields
namespace AnointedAutomation.Concepts.ScriptureGrounding
{
    /// <summary>
    /// The result of one <see cref="QuoteVerifier.Verify"/> call.
    /// </summary>
    public sealed record QuoteCheck
    {
        /// <summary>
        /// Creates a check.
        /// </summary>
        /// <param name="editionCode">The edition asked for.</param>
        /// <param name="reference">The reference asked for.</param>
        /// <param name="quote">The quoted words.</param>
        /// <param name="status">The outcome.</param>
        /// <param name="edition">The loaded edition, or null when unavailable.</param>
        /// <param name="storedText">The full stored text of the reference, or null when the edition or verse is missing.</param>
        public QuoteCheck(string editionCode, ScriptureReference reference, string quote, QuoteStatus status, CorpusEdition? edition, string? storedText)
        {
            EditionCode = editionCode;
            Reference = reference;
            Quote = quote;
            Status = status;
            Edition = edition;
            StoredText = storedText;
        }

        /// <summary>Gets the loaded edition (license and attribution), or null when unavailable.</summary>
        public CorpusEdition? Edition { get; }

        /// <summary>Gets the edition asked for.</summary>
        public string EditionCode { get; }

        /// <summary>Gets the quoted words.</summary>
        public string Quote { get; }

        /// <summary>Gets the reference asked for.</summary>
        public ScriptureReference Reference { get; }

        /// <summary>Gets the outcome.</summary>
        public QuoteStatus Status { get; }

        /// <summary>Gets the full stored text, always returned with a partial match.</summary>
        public string? StoredText { get; }
    }
}
