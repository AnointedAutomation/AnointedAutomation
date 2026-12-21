// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{
    /// <summary>
    /// Every finding of one run, with the counts a person or a CI gate reads. The report passes when it holds no error;
    /// warnings and info do not fail it, which is why the two unconfirmed rules are warnings.
    /// </summary>
    public sealed class ComplianceReport
    {
        /// <summary>Creates a report.</summary>
        /// <param name="Findings">The findings, in rule order then export order. Not null.</param>
        /// <exception cref="ArgumentNullException">The finding list is null.</exception>
        public ComplianceReport(IReadOnlyList<AdGrantsFinding> Findings)
        {
            if (Findings == null)
            {
                throw new ArgumentNullException(nameof(Findings));
            }

            this.Findings = Findings;
        }

        /// <summary>The number of error findings.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int errorCount { get { return this.Count(AdGrantSeverity.Error); } }

        /// <summary>The findings, in rule order then export order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<AdGrantsFinding> Findings { get; }

        /// <summary>The number of info findings.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public int infoCount { get { return this.Count(AdGrantSeverity.Info); } }

        /// <summary>True when no finding has <see cref="AdGrantSeverity.Error"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool Passed { get { return this.errorCount == 0; } }

        /// <summary>The number of warning findings.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int warningCount { get { return this.Count(AdGrantSeverity.Warning); } }

        /// <summary>Counts the findings of one severity.</summary>
        /// <param name="severity">The severity to count.</param>
        /// <returns>The number of findings with that severity.</returns>
        public int Count(AdGrantSeverity severity)
        {
            int count = 0;
            for (int i = 0; i < this.Findings.Count; i++)
            {
                if (this.Findings[i].severity == severity)
                {
                    count++;
                }
            }
            return count;
        }
    }
}
