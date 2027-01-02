// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;

using static AnointedAutomation.Deliverability.ReportSerialization;

namespace AnointedAutomation.Deliverability
{

    /// <summary>
    /// One machine-readable result: a stable code, a severity, a human message, the raw record or header text it is
    /// about, and the specification or guideline that explains the rule. The shape matches
    /// <c>AnointedAutomation.SEO.SeoFinding</c> so both kits report the same way, without a package dependency between
    /// them.
    /// </summary>
    public sealed class DeliverabilityFinding
    {
        /// <summary>Creates a finding.</summary>
        /// <param name="code">Stable dotted code, for example <c>spf.record.missing</c>. Not null or empty.</param>
        /// <param name="severity">How much it matters. <see cref="DeliverabilitySeverity.None"/> is rejected.</param>
        /// <param name="message">Human readable explanation. Not null or empty.</param>
        /// <param name="evidence">The raw record, header or value the finding is about. Not null or empty.</param>
        /// <param name="docUrl">Absolute https RFC or guideline URL that explains the rule. Not null or empty.</param>
        /// <exception cref="ArgumentException">
        /// The code, message, evidence or docUrl is null or empty, or the severity is None.
        /// </exception>
        public DeliverabilityFinding(string code, DeliverabilitySeverity severity, string message, string evidence, string docUrl)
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
            if (string.IsNullOrWhiteSpace(evidence))
            {
                throw new ArgumentException("A finding needs evidence.", nameof(evidence));
            }
            if (string.IsNullOrWhiteSpace(docUrl))
            {
                throw new ArgumentException("A finding needs a documentation URL.", nameof(docUrl));
            }

            Code = code;
            Severity = severity;
            Message = message;
            Evidence = evidence;
            DocUrl = docUrl;
        }

        /// <summary>Stable dotted code, for example <c>spf.record.missing</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Code { get; }

        /// <summary>Absolute https RFC or guideline URL that explains the rule.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string DocUrl { get; }

        /// <summary>The raw record, header or value the finding is about.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string Evidence { get; }

        /// <summary>Human readable explanation.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Message { get; }

        /// <summary>How much the finding matters.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public DeliverabilitySeverity Severity { get; }

        /// <summary>Renders the finding as <c>[Severity] code: message (evidence) docUrl</c>.</summary>
        /// <returns>The readable line.</returns>
        public override string ToString()
        {
            return "[" + Severity + "] " + Code + ": " + Message + " (" + Evidence + ") " + DocUrl;
        }
    }
}
