// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields
namespace AnointedAutomation.Concepts.ScriptureGrounding
{
    /// <summary>
    /// The outcome of checking quoted words against a verse. Verified means the words are really in that verse of that
    /// edition; it says nothing about whether an interpretation is right.
    /// </summary>
    public enum QuoteStatus
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>The quote is the whole stored text.</summary>
        Verified = 1,

        /// <summary>The quote is a contiguous run of whole words of the stored text; read it with the full text.</summary>
        VerifiedPartial = 2,

        /// <summary>The verse exists but the quoted words are not in it.</summary>
        WordingMismatch = 3,

        /// <summary>The edition is loaded but the verse (or a verse of the range) is not in it.</summary>
        VerseNotFound = 4,

        /// <summary>The named edition is not loaded. Another edition is never used instead.</summary>
        EditionUnavailable = 5,
    }
}
