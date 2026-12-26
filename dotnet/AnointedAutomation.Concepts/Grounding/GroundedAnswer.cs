// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields
using System.Collections.Generic;
using AnointedAutomation.Concepts.Reasoning;
using AnointedAutomation.Concepts.Reasoning.Language.FreeText;

namespace AnointedAutomation.Concepts.ScriptureGrounding
{
    /// <summary>
    /// A <see cref="FreeTextAnswer"/> with the profile it was grounded in and the evidence checks of its quotes and
    /// words. A verified quote proves only that the words are in that verse; the interpretation always stays
    /// <see cref="VerificationStatus.Unverified"/> here, and only the owner promotes one.
    /// </summary>
    public sealed record GroundedAnswer
    {
        /// <summary>
        /// Creates a grounded answer.
        /// </summary>
        /// <param name="answer">The model's answer, unchanged.</param>
        /// <param name="profile">The profile the prompt carried.</param>
        /// <param name="quoteChecks">The quote checks.</param>
        /// <param name="wordChecks">The original-language word checks.</param>
        public GroundedAnswer(FreeTextAnswer answer, GroundingProfile profile, IEnumerable<QuoteCheck> quoteChecks, IEnumerable<WordCheck> wordChecks)
        {
            Answer = ReasoningGuard.NotNull(answer, nameof(answer));
            ReasoningGuard.NotNull(profile, nameof(profile));
            ProfileId = profile.Id;
            ProfileVersion = profile.Version;
            ProfileHash = profile.ContentHash;
            QuoteChecks = ReasoningGuard.CopyOf(quoteChecks, nameof(quoteChecks));
            WordChecks = ReasoningGuard.CopyOf(wordChecks, nameof(wordChecks));
            InterpretationStatus = VerificationStatus.Unverified;
        }

        /// <summary>Gets the model's answer.</summary>
        public FreeTextAnswer Answer { get; }

        /// <summary>Gets the interpretation status: always Unverified.</summary>
        public VerificationStatus InterpretationStatus { get; }

        /// <summary>Gets the profile content hash.</summary>
        public string ProfileHash { get; }

        /// <summary>Gets the profile id.</summary>
        public string ProfileId { get; }

        /// <summary>Gets the profile version.</summary>
        public string ProfileVersion { get; }

        /// <summary>Gets the quote checks.</summary>
        public IReadOnlyList<QuoteCheck> QuoteChecks { get; }

        /// <summary>Gets the word checks.</summary>
        public IReadOnlyList<WordCheck> WordChecks { get; }
    }
}
