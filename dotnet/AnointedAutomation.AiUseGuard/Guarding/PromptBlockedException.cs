// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.AiUseGuard.Guarding
{
    /// <summary>
    /// Thrown when a detector whose action is <see cref="SensitiveContentAction.Block"/> matches the prompt. The guard
    /// stops before it masks or calls a language model, so a prompt that must never leave can never leave. The
    /// exception carries the category only; it never holds the matched value or the prompt.
    /// </summary>
    public sealed class PromptBlockedException : Exception
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="category">The category that refused the prompt. Not null or blank.</param>
        /// <exception cref="ArgumentException">The category is null or blank.</exception>
        public PromptBlockedException(string category)
            : base(BuildMessage(category))
        {
            if (string.IsNullOrWhiteSpace(category))
            {
                throw new ArgumentException("A blocked prompt needs the category that blocked it.", nameof(category));
            }

            Category = category;
        }

        /// <summary>The category that refused the prompt.</summary>
        public string Category { get; }

        /// <summary>Builds the message from the category, never from the prompt.</summary>
        /// <param name="category">The category that refused the prompt.</param>
        /// <returns>The message.</returns>
        private static string BuildMessage(string category)
        {
            return "Prompt blocked by the AI use guard: category '" + category + "'.";
        }
    }
}
