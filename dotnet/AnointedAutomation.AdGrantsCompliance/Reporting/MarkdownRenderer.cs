// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AnointedAutomation.AdGrantsCompliance.Reporting
{
    /// <summary>
    /// Writes a report as a plain-language Markdown checklist. Every rule gets a section, in rule id order, with what the
    /// policy says, why it matters, the findings and the policy page with the date that page was checked. A rule the
    /// current policy text does not fully confirm carries a note, so a reader is never told something false. The output
    /// uses LF line endings and ends with one newline.
    /// </summary>
    public static class MarkdownRenderer
    {
        /// <summary>The note an unconfirmed rule carries.</summary>
        internal const string UnconfirmedNote =
            "**Note:** the current policy text does not fully confirm this rule; treat it as a risk.";

        /// <summary>Renders the report as Markdown.</summary>
        /// <param name="report">The report. Not null.</param>
        /// <param name="rules">The rules that ran. Not null.</param>
        /// <returns>The Markdown document, with one section per rule in rule id order.</returns>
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

            List<AdGrantsRule> ordered = new List<AdGrantsRule>(rules);
            ordered.Sort(CompareRules);

            StringBuilder builder = new StringBuilder();
            builder.Append("# Google Ad Grants compliance report").Append('\n');
            builder.Append('\n');
            builder.Append("Result: ").Append(report.Passed ? "PASS" : "FAIL").Append(". Errors: ");
            builder.Append(Count(report.errorCount)).Append(". Warnings: ");
            builder.Append(Count(report.warningCount)).Append(". Info: ");
            builder.Append(Count(report.infoCount)).Append('.').Append('\n');

            for (int i = 0; i < ordered.Count; i++)
            {
                AppendRule(builder, ordered[i], report);
            }

            return builder.ToString();
        }

        /// <summary>Orders two rules by id, so two runs list them the same way.</summary>
        /// <param name="left">One rule.</param>
        /// <param name="right">The other rule.</param>
        /// <returns>The ordinal comparison of their ids.</returns>
        private static int CompareRules(AdGrantsRule left, AdGrantsRule right)
        {
            return string.CompareOrdinal(left.Id, right.Id);
        }

        /// <summary>Writes the section of one rule.</summary>
        /// <param name="builder">The document so far.</param>
        /// <param name="rule">The rule.</param>
        /// <param name="report">The report that holds its findings.</param>
        private static void AppendRule(StringBuilder builder, AdGrantsRule rule, ComplianceReport report)
        {
            builder.Append('\n');
            builder.Append("## ").Append(rule.Title).Append(" (").Append(rule.Id).Append(')').Append('\n');
            builder.Append('\n').Append("**Status:** ").Append(Status(rule, report)).Append('\n');
            builder.Append('\n').Append("**What the policy says:** ").Append(rule.PolicySummary).Append('\n');
            builder.Append('\n').Append("**Why it matters:** ").Append(rule.WhyItMatters).Append('\n');
            builder.Append('\n');

            int findings = 0;
            for (int i = 0; i < report.Findings.Count; i++)
            {
                AdGrantsFinding finding = report.Findings[i];
                if (string.Equals(finding.RuleId, rule.Id, StringComparison.Ordinal))
                {
                    builder.Append("- ").Append(finding.Message).Append('\n');
                    findings++;
                }
            }

            if (findings == 0)
            {
                builder.Append("- Nothing to fix.").Append('\n');
            }

            builder.Append('\n').Append("**Source:** ").Append(rule.Source.Url).Append(" (verified ");
            builder.Append(rule.Source.verifiedOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            builder.Append(')').Append('\n');

            if (rule.confidence == FindingConfidence.Unconfirmed)
            {
                builder.Append('\n').Append(UnconfirmedNote).Append('\n');
            }
        }

        /// <summary>Names the worst finding of one rule, or Pass when it has none.</summary>
        /// <param name="rule">The rule.</param>
        /// <param name="report">The report that holds its findings.</param>
        /// <returns>Error, Warning, Info or Pass.</returns>
        private static string Status(AdGrantsRule rule, ComplianceReport report)
        {
            AdGrantSeverity worst = AdGrantSeverity.None;
            for (int i = 0; i < report.Findings.Count; i++)
            {
                AdGrantsFinding finding = report.Findings[i];
                if (!string.Equals(finding.RuleId, rule.Id, StringComparison.Ordinal))
                {
                    continue;
                }
                if (finding.severity > worst)
                {
                    worst = finding.severity;
                }
            }

            if (worst == AdGrantSeverity.None)
            {
                return "Pass";
            }

            return worst.ToString();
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
