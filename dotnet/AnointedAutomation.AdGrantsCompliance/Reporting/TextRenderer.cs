// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AnointedAutomation.AdGrantsCompliance.Reporting
{
    /// <summary>
    /// Writes a report as one plain line per finding for a terminal or a log, then the counts. The output uses LF line
    /// endings and ends with one newline, so the same report gives the same bytes on every machine.
    /// </summary>
    public static class TextRenderer
    {
        /// <summary>Renders the report as plain text.</summary>
        /// <param name="report">The report. Not null.</param>
        /// <param name="rules">The rules that ran, in their run order. Not null.</param>
        /// <returns>One line per finding, then the summary line.</returns>
        /// <exception cref="ArgumentNullException">The report or the rule list is null.</exception>
        public static string Render(ComplianceReport report, IReadOnlyList<AdGrantsRule> rules)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < report.Findings.Count; i++)
            {
                AdGrantsFinding finding = report.Findings[i];
                builder.Append(finding.severity.ToString().ToUpperInvariant()).Append(' ');
                builder.Append(finding.RuleId).Append(' ');
                if (finding.Subject == null)
                {
                    builder.Append("account");
                }
                else
                {
                    builder.Append(finding.Subject);
                }
                builder.Append(": ").Append(finding.Message).Append('\n');
            }

            builder.Append("Result: ").Append(report.Passed ? "PASS" : "FAIL").Append(" (");
            builder.Append(Count(report.errorCount)).Append(" error(s), ");
            builder.Append(Count(report.warningCount)).Append(" warning(s), ");
            builder.Append(Count(report.infoCount)).Append(" info finding(s)).").Append('\n');

            return builder.ToString();
        }

        /// <summary>Formats a count with the invariant culture.</summary>
        /// <param name="value">The count.</param>
        /// <returns>The number as text.</returns>
        private static string Count(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
