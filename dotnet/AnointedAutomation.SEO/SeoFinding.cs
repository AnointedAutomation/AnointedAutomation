// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO
{

    /// <summary>
    /// One machine-readable result: a stable code, a severity, a human message and the page or URL it concerns. Scores
    /// are computed from these, so every checker reports through this type.
    /// </summary>
    public sealed class SeoFinding
    {
        /// <summary>Creates a finding.</summary>
        /// <param name="code">Stable dotted code, for example <c>meta.title.missing</c>. Not null or empty.</param>
        /// <param name="severity">How much it matters. <see cref="SeoSeverity.None"/> is rejected.</param>
        /// <param name="message">Human readable explanation. Not null or empty.</param>
        /// <param name="page">The page, file or URL the finding concerns, when there is one.</param>
        /// <exception cref="ArgumentException">A code or message is null or empty, or the severity is None.</exception>
        public SeoFinding(string code, SeoSeverity severity, string message, string? page = null)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                throw new ArgumentException("A finding needs a code.", nameof(code));
            }
            if (severity == SeoSeverity.None)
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
            Page = page;
        }

        /// <summary>Stable dotted code, for example <c>meta.title.missing</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Code { get; }

        /// <summary>Human readable explanation.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Message { get; }

        /// <summary>The page, file or URL the finding concerns, when there is one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? Page { get; }

        /// <summary>How much the finding matters.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public SeoSeverity Severity { get; }

        /// <summary>Renders the finding as <c>[Severity] code: message (page)</c>.</summary>
        /// <returns>The readable line.</returns>
        public override string ToString()
        {
            string suffix = string.IsNullOrWhiteSpace(Page) ? string.Empty : " (" + Page + ")";
            return "[" + Severity + "] " + Code + ": " + Message + suffix;
        }
    }
}
