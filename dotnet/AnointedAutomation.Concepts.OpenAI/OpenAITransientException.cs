// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Concepts.OpenAI
{
    /// <summary>
    /// The OpenAI API kept failing with a transient error (a 429 rate limit, 408, 5xx, a network error or a
    /// timeout) after every bounded retry. The inner exception is the last SDK error. Callers may try again later.
    /// </summary>
    public sealed class OpenAITransientException : Exception
    {
        /// <summary>
        /// Creates the exception.
        /// </summary>
        /// <param name="message">What failed.</param>
        /// <param name="attempts">How many calls were made.</param>
        /// <param name="inner">The last transient error.</param>
        public OpenAITransientException(string message, int attempts, Exception inner)
            : base(message, inner)
        {
            Attempts = attempts;
        }

        /// <summary>
        /// How many calls were made before giving up.
        /// </summary>
        public int Attempts { get; }
    }
}
