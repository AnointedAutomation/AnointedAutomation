// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace AnointedAutomation.Compliance
{

    /// <summary>
    /// One finding, flattened for paging: no evidence lines and no source text, only the project relative location.
    /// </summary>
    public sealed class AuditFinding
    {
        /// <summary>The control the finding belongs to.</summary>
        public string ControlId { get; set; } = string.Empty;

        /// <summary>The path relative to the checkout, or empty for the repository as a whole.</summary>
        public string FilePath { get; set; } = string.Empty;

        /// <summary>The 1-based line, or 0 when the finding is not about one line.</summary>
        public int line { get; set; }

        /// <summary>What is wrong.</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>How to fix it.</summary>
        public string Remediation { get; set; } = string.Empty;

        /// <summary>The stable rule id.</summary>
        public string RuleId { get; set; } = string.Empty;

        /// <summary>The severity.</summary>
        public FindingSeverity severity { get; set; }

        /// <summary>
        /// Throws when the finding has no rule or control id, an unknown severity, a negative line, or a path that is
        /// absolute or climbs out of the checkout.
        /// </summary>
        /// <exception cref="InvalidOperationException">The finding is not consistent.</exception>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(RuleId) || string.IsNullOrWhiteSpace(ControlId))
            {
                throw new InvalidOperationException("An audit finding has no rule or control id.");
            }

            if (!Enum.IsDefined(typeof(FindingSeverity), severity) || severity == FindingSeverity.Unknown)
            {
                throw new InvalidOperationException("Audit finding " + RuleId + " has no known severity.");
            }

            if (line < 0)
            {
                throw new InvalidOperationException("Audit finding " + RuleId + " has a negative line.");
            }

            if (!AuditContract.IsProjectRelative(FilePath))
            {
                throw new InvalidOperationException("Audit finding " + RuleId + " has a path that is not relative to the checkout.");
            }
        }
    }
}
