// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// Thrown when a detector whose action is <see cref="SensitiveContentAction.Block"/> matches the prompt. The guard
    /// stops before it masks, writes an audit entry or calls a language model, so a prompt that must never leave can
    /// never leave. The message names the detector and the category only; it never holds the matched value.
    /// </summary>
    public sealed class PromptBlockedException : Exception
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="detectorId">The detector that refused the prompt. Not null or blank.</param>
        /// <param name="category">The category that refused it. <see cref="RedactionCategory.None"/> is rejected.</param>
        /// <exception cref="ArgumentException">The detector id is blank or the category is <see cref="RedactionCategory.None"/>.</exception>
        public PromptBlockedException(string detectorId, RedactionCategory category)
            : base(BuildMessage(detectorId, category))
        {
            if (string.IsNullOrWhiteSpace(detectorId))
            {
                throw new ArgumentException("A blocked prompt needs the detector that blocked it.", nameof(detectorId));
            }
            if (category == RedactionCategory.None)
            {
                throw new ArgumentException("A blocked prompt needs the category that blocked it.", nameof(category));
            }

            DetectorId = detectorId;
            this.category = category;
        }

        /// <summary>The detector that refused the prompt.</summary>
        public string DetectorId { get; }

        /// <summary>The category that refused the prompt.</summary>
        public RedactionCategory category { get; }

        /// <summary>Builds the message from the detector and the category, never from the prompt.</summary>
        /// <param name="detectorId">The detector that refused the prompt.</param>
        /// <param name="category">The category that refused it.</param>
        /// <returns>The message.</returns>
        private static string BuildMessage(string detectorId, RedactionCategory category)
        {
            return "The prompt was blocked by the detector '" + detectorId + "' for the category '" + category + "'.";
        }
    }
}
