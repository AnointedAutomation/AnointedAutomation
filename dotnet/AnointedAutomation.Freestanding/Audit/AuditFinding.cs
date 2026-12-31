// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Freestanding.Audit
{
    /// <summary>
    /// One audit finding tied to an image.
    /// </summary>
    public sealed class AuditFinding
    {
        /// <summary>
        /// Creates a finding.
        /// </summary>
        /// <param name="code">The finding code.</param>
        /// <param name="message">The human-readable message.</param>
        /// <param name="symbol">The symbol name, or an empty string when the finding is not symbol-specific.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when an argument is empty.</exception>
        public AuditFinding(string code, string message, string symbol)
        {
            if (code == null)
            {
                throw new ArgumentNullException(nameof(code));
            }

            if (string.Equals(code, string.Empty, StringComparison.Ordinal))
            {
                throw new ArgumentException("The finding code must not be empty.", nameof(code));
            }

            if (message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }

            if (string.Equals(message, string.Empty, StringComparison.Ordinal))
            {
                throw new ArgumentException("The finding message must not be empty.", nameof(message));
            }

            if (symbol == null)
            {
                throw new ArgumentNullException(nameof(symbol));
            }

            Code = code;
            Message = message;
            Symbol = symbol;
        }

        /// <summary>The finding code.</summary>
        public string Code { get; }

        /// <summary>The human-readable message.</summary>
        public string Message { get; }

        /// <summary>The symbol name, or an empty string when the finding is not symbol-specific.</summary>
        public string Symbol { get; }
    }
}
