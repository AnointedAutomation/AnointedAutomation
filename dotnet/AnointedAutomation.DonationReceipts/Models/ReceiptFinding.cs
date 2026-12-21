// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DonationReceipts
{
    /// <summary>
    /// How much a <see cref="ReceiptFinding"/> matters. <see cref="None"/> is the undetermined value (the enum
    /// convention for value 0); it is never produced by a rule.
    /// </summary>
    public enum ReceiptSeverity
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>Worth knowing, nothing to fix.</summary>
        Info = 1,

        /// <summary>A real problem that does not void the acknowledgment.</summary>
        Warning = 2,

        /// <summary>The acknowledgment cannot be issued correctly as it stands.</summary>
        Error = 3
    }

    /// <summary>
    /// One machine-readable result: a stable code, a severity, a human message and the gift or donor it concerns. The
    /// shape is the same as <c>AnointedAutomation.SEO.SeoFinding</c> so both kits report the same way, without a
    /// package dependency between them.
    /// </summary>
    public sealed class ReceiptFinding
    {
        /// <summary>Creates a finding.</summary>
        /// <param name="code">Stable dotted code, for example <c>gift.amount.missing</c>. Not null or empty.</param>
        /// <param name="severity">How much it matters. <see cref="ReceiptSeverity.None"/> is rejected.</param>
        /// <param name="message">Human readable explanation. Not null or empty.</param>
        /// <param name="subjectId">The gift or donor id the finding concerns, when there is one.</param>
        /// <exception cref="ArgumentException">A code or message is null or empty, or the severity is None.</exception>
        public ReceiptFinding(string code, ReceiptSeverity severity, string message, string? subjectId = null)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                throw new ArgumentException("A finding needs a code.", nameof(code));
            }
            if (severity == ReceiptSeverity.None)
            {
                throw new ArgumentException("A finding needs a severity.", nameof(severity));
            }
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("A finding needs a message.", nameof(message));
            }
            Code = code;
            Severity = severity;
            Message = message;
            SubjectId = subjectId;
        }

        /// <summary>Stable dotted code, for example <c>gift.amount.missing</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Code { get; }

        /// <summary>Human readable explanation.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Message { get; }

        /// <summary>How much the finding matters.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public ReceiptSeverity Severity { get; }

        /// <summary>The gift or donor id the finding concerns, when there is one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? SubjectId { get; }

        /// <summary>Renders the finding as <c>[Severity] code: message (subjectId)</c>.</summary>
        /// <returns>The readable line.</returns>
        public override string ToString()
        {
            string suffix = string.IsNullOrWhiteSpace(SubjectId) ? string.Empty : " (" + SubjectId + ")";
            return "[" + Severity + "] " + Code + ": " + Message + suffix;
        }
    }
}
