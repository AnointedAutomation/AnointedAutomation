// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Pagination
{
    /// <summary>
    /// Thrown when a cursor token cannot be decoded: bad base64url, bad JSON, a missing or wrongly-typed
    /// field, an unsupported version, or a direction that does not match the requested one.
    /// </summary>
    public sealed class CursorFormatException : FormatException
    {
        /// <summary>
        /// Creates the exception with a message.
        /// </summary>
        /// <param name="message">The message explaining why the cursor token could not be decoded.</param>
        public CursorFormatException(string message)
            : base(message)
        {
        }

        /// <summary>
        /// Creates the exception with a message and the inner exception that caused the failure.
        /// </summary>
        /// <param name="message">The message explaining why the cursor token could not be decoded.</param>
        /// <param name="inner">The exception that caused the failure.</param>
        public CursorFormatException(string message, Exception inner)
            : base(message, inner)
        {
        }
    }
}
