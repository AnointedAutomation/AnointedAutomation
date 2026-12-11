// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Deliverability
{
    /// <summary>
    /// One machine-readable result: a stable code, a severity, a human message and the domain, selector, header or
    /// campaign it concerns. The shape matches <c>AnointedAutomation.SEO.SeoFinding</c> so both kits report the same
    /// way, without a package dependency between them.
    /// </summary>
    public sealed class DeliverabilityFinding
    {
        /// <summary>Creates a finding.</summary>
        /// <param name="code">Stable dotted code, for example <c>spf.record.missing</c>. Not null or empty.</param>
        /// <param name="severity">How much it matters. <see cref="DeliverabilitySeverity.None"/> is rejected.</param>
        /// <param name="message">Human readable explanation. Not null or empty.</param>
        /// <param name="subject">The domain, selector, header or campaign id the finding concerns, when there is one.</param>
        /// <exception cref="ArgumentException">The code or message is null or empty, or the severity is None.</exception>
        public DeliverabilityFinding(string code, DeliverabilitySeverity severity, string message, string? subject = null)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                throw new ArgumentException("A finding needs a code.", nameof(code));
            }
            if (severity == DeliverabilitySeverity.None)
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
            Subject = subject;
        }

        /// <summary>Stable dotted code, for example <c>spf.record.missing</c>.</summary>
        public string Code { get; }

        /// <summary>How much the finding matters.</summary>
        public DeliverabilitySeverity Severity { get; }

        /// <summary>Human readable explanation.</summary>
        public string Message { get; }

        /// <summary>The domain, selector, header or campaign id the finding concerns, when there is one.</summary>
        public string? Subject { get; }

        /// <summary>Renders the finding as <c>[Severity] code: message (subject)</c>.</summary>
        /// <returns>The readable line.</returns>
        public override string ToString()
        {
            string suffix = string.IsNullOrWhiteSpace(Subject) ? string.Empty : " (" + Subject + ")";
            return "[" + Severity + "] " + Code + ": " + Message + suffix;
        }
    }
}
