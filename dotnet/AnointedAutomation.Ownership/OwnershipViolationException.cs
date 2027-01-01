// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Ownership
{
    /// <summary>
    /// Thrown when a hosted ownership call violates the contract. <see cref="Result"/> carries the same value the
    /// freestanding cell returns.
    /// </summary>
    public sealed class OwnershipViolationException : InvalidOperationException
    {
        private static readonly string[] messages = new string[]
        {
            "The ownership contract succeeded; nothing is refused.",
            "The owner was moved to a successor; use the successor instead.",
            "The owner was already released; release runs exactly once.",
            "A shared lease is open; move and release wait until every shared lease ends.",
            "An exclusive lease is open; move and release wait until it ends.",
            "The lease generation does not match the cell; the lease handle is stale.",
            "No lease of that kind is open; the lease was already released.",
            "An argument is not valid.",
            "A counter reached its limit.",
            "The lease handle names a lease of another kind."
        };

        /// <summary>
        /// Creates the exception for one cell result.
        /// </summary>
        /// <param name="result">The cell result that refused the call.</param>
        public OwnershipViolationException(OwnershipResult result)
            : base(MessageFor(result))
        {
            Result = result;
        }

        /// <summary>
        /// Creates the exception for one cell result with a caller-supplied message.
        /// </summary>
        /// <param name="result">The cell result that refused the call.</param>
        /// <param name="message">The message that names the refused call and the bad value. Must not be null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="message"/> is null.</exception>
        public OwnershipViolationException(OwnershipResult result, string message)
            : base(RequireMessage(message))
        {
            Result = result;
        }

        /// <summary>
        /// The cell result that refused the call.
        /// </summary>
        public OwnershipResult Result { get; }

        private static string MessageFor(OwnershipResult result)
        {
            int index = (int)result;
            if (index < 0 || index >= messages.Length)
            {
                return "The ownership contract refused the call: " + result.ToString() + ".";
            }

            return messages[index];
        }

        private static string RequireMessage(string message)
        {
            ArgumentNullException.ThrowIfNull(message);
            return message;
        }
    }
}
