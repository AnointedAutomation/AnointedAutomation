// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;

namespace AnointedAutomation.A11yAudit.Report
{
    /// <summary>
    /// Writes the report for the people who own the content, in plain words: what a visitor cannot do, how many problems
    /// there are, what to fix first and where each one sits. Three formats share the same numbers and the same order, so
    /// the text, the Markdown and the HTML can never disagree.
    /// </summary>
    public static class A11yReportWriter
    {
        /// <summary>How many rule groups "what to fix first" lists.</summary>
        private const int TopRuleCount = 5;

        /// <summary>Writes the report as one HTML page, with no script and no external file.</summary>
        /// <param name="site">The run to report. Not null.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="site"/> is null.</exception>
        public static string ToHtml(A11ySiteResult site)
        {
            if (site == null)
            {
                throw new ArgumentNullException(nameof(site));
            }

            StringBuilder html = new StringBuilder();
            html.Append("<!DOCTYPE html>\n<html lang=\"en\">\n<head>\n<meta charset=\"utf-8\">\n");
            html.Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n");
            html.Append("<title>Accessibility report for ").Append(Encode(site.SiteUrl)).Append("</title>\n");
            html.Append("<style>body{font-family:system-ui,sans-serif;line-height:1.5;margin:2rem auto;max-width:60rem;padding:0 1rem;color:#111}"
                + "h1,h2{line-height:1.2}table{border-collapse:collapse}th,td{border:1px solid #999;padding:.3rem .6rem;text-align:left}"
                + "code{background:#f2f2f2;padding:0 .2rem}.impact-critical{color:#8b0000;font-weight:bold}.impact-serious{color:#a33}"
                + ".impact-moderate{color:#664d00}.impact-minor{color:#444}.limitation{border-top:1px solid #999;margin-top:2rem;padding-top:1rem}</style>\n");
            html.Append("</head>\n<body>\n");
            html.Append("<h1>Accessibility report for ").Append(Encode(site.SiteUrl)).Append("</h1>\n");
            html.Append("<p>").Append(Encode(Summary(site))).Append("</p>\n");

            html.Append("<table>\n<caption>Problems by how much they block a visitor</caption>\n");
            html.Append("<tr><th scope=\"col\">How much it blocks</th><th scope=\"col\">Problems</th></tr>\n");
            AppendHtmlCountRow(html, "Critical", site, A11yImpact.Critical);
            AppendHtmlCountRow(html, "Serious", site, A11yImpact.Serious);
            AppendHtmlCountRow(html, "Moderate", site, A11yImpact.Moderate);
            AppendHtmlCountRow(html, "Minor", site, A11yImpact.Minor);
            html.Append("</table>\n");

            AppendHtmlTopFixes(html, GroupRules(site));
            AppendHtmlPages(html, site);
            AppendHtmlSiteFindings(html, site);

            html.Append("<p class=\"limitation\">").Append(Encode(Limitation())).Append("</p>\n");
            html.Append("</body>\n</html>\n");
            return html.ToString();
        }

        /// <summary>Writes the report as Markdown for a pull request or a wiki page.</summary>
        /// <param name="site">The run to report. Not null.</param>
        /// <returns>The report.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="site"/> is null.</exception>
        public static string ToMarkdown(A11ySiteResult site)
        {
            if (site == null)
            {
                throw new ArgumentNullException(nameof(site));
            }

            StringBuilder text = new StringBuilder();
            text.Append("# Accessibility report for ").Append(site.SiteUrl).Append('\n');
            text.Append('\n');
            text.Append(Summary(site)).Append('\n');
            text.Append('\n');
            text.Append("| How much it blocks | Problems |\n|---|---:|\n");
            text.Append("| Critical | ").Append(Count(site, A11yImpact.Critical)).Append(" |\n");
            text.Append("| Serious | ").Append(Count(site, A11yImpact.Serious)).Append(" |\n");
            text.Append("| Moderate | ").Append(Count(site, A11yImpact.Moderate)).Append(" |\n");
            text.Append("| Minor | ").Append(Count(site, A11yImpact.Minor)).Append(" |\n");
            text.Append('\n');

            AppendMarkdownTopFixes(text, GroupRules(site));
            AppendMarkdownPages(text, site);
            AppendMarkdownSiteFindings(text, site);

            text.Append("---\n\n").Append(Limitation());
            return text.ToString();
        }

        /// <summary>Writes the report as plain text for a terminal or a plain file.</summary>
        /// <param name="site">The run to report. Not null.</param>
        /// <returns>The report.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="site"/> is null.</exception>
        public static string ToText(A11ySiteResult site)
        {
            if (site == null)
            {
                throw new ArgumentNullException(nameof(site));
            }

            StringBuilder text = new StringBuilder();
            text.Append("Accessibility report for ").Append(site.SiteUrl).Append('\n');
            text.Append('\n');
            text.Append(Summary(site)).Append('\n');
            text.Append('\n');

            IReadOnlyList<RuleGroup> groups = GroupRules(site);
            if (groups.Count > 0)
            {
                text.Append("What to fix first:").Append('\n');
                int shown = 0;
                for (int i = 0; i < groups.Count && shown < TopRuleCount; i++)
                {
                    shown++;
                    text.Append("  ").Append(shown.ToString(CultureInfo.InvariantCulture)).Append(". ")
                        .Append(groups[i].ruleId).Append(" (").Append(groups[i].count.ToString(CultureInfo.InvariantCulture))
                        .Append(groups[i].count == 1 ? " place): " : " places): ")
                        .Append(groups[i].help).Append('\n');
                    text.Append("     ").Append(groups[i].helpUrl).Append('\n');
                }
                text.Append('\n');
            }

            for (int i = 0; i < site.Pages.Count; i++)
            {
                A11yPageResult page = site.Pages[i];
                text.Append("Page ").Append(page.Url).Append('\n');
                if (page.Failure != null)
                {
                    text.Append("  Could not be read: ").Append(page.Failure).Append('\n');
                    text.Append('\n');
                    continue;
                }

                if (page.Findings.Count == 0)
                {
                    text.Append("  No problem found by the checks that can run without a browser.").Append('\n');
                    text.Append('\n');
                    continue;
                }

                WriteTextFindings(text, page.Findings);
                text.Append('\n');
            }

            if (site.SiteFindings.Count > 0)
            {
                text.Append("Problems on the site as a whole:").Append('\n');
                WriteTextFindings(text, site.SiteFindings);
                text.Append('\n');
            }

            text.Append(Limitation());
            return text.ToString();
        }

        /// <summary>Writes one row of the impact table.</summary>
        /// <param name="html">The page so far.</param>
        /// <param name="label">The plain-language label.</param>
        /// <param name="site">The run to read.</param>
        /// <param name="impact">The impact of the row.</param>
        private static void AppendHtmlCountRow(StringBuilder html, string label, A11ySiteResult site, A11yImpact impact)
        {
            html.Append("<tr><td>").Append(label).Append("</td><td>")
                .Append(Count(site, impact).ToString(CultureInfo.InvariantCulture)).Append("</td></tr>\n");
        }

        /// <summary>Appends the per-page sections of the HTML report.</summary>
        /// <param name="html">The page so far.</param>
        /// <param name="site">The run to report.</param>
        private static void AppendHtmlPages(StringBuilder html, A11ySiteResult site)
        {
            for (int i = 0; i < site.Pages.Count; i++)
            {
                A11yPageResult page = site.Pages[i];
                html.Append("<h2>").Append(Encode(page.Url)).Append("</h2>\n");
                if (page.Failure != null)
                {
                    html.Append("<p>Could not be read: ").Append(Encode(page.Failure)).Append("</p>\n");
                    continue;
                }

                if (page.Findings.Count == 0)
                {
                    html.Append("<p>No problem found by the checks that can run without a browser.</p>\n");
                    continue;
                }

                html.Append("<ul>\n");
                for (int f = 0; f < page.Findings.Count; f++)
                {
                    A11yFinding finding = page.Findings[f];
                    html.Append("<li><span class=\"impact-").Append(finding.impact.ToString().ToLowerInvariant()).Append("\">")
                        .Append(finding.impact.ToString()).Append("</span> <code>").Append(Encode(finding.RuleId))
                        .Append("</code> line ").Append(finding.line.ToString(CultureInfo.InvariantCulture))
                        .Append(": ").Append(Encode(finding.Message)).Append(" <code>")
                        .Append(Encode(finding.Path)).Append("</code> <code>")
                        .Append(finding.Snippet).Append("</code></li>\n");
                }
                html.Append("</ul>\n");
            }
        }

        /// <summary>Appends the site-wide findings section of the HTML report.</summary>
        /// <param name="html">The page so far.</param>
        /// <param name="site">The run to report.</param>
        private static void AppendHtmlSiteFindings(StringBuilder html, A11ySiteResult site)
        {
            if (site.SiteFindings.Count > 0)
            {
                html.Append("<h2>The site as a whole</h2>\n<ul>\n");
                for (int f = 0; f < site.SiteFindings.Count; f++)
                {
                    A11yFinding finding = site.SiteFindings[f];
                    html.Append("<li><span class=\"impact-").Append(finding.impact.ToString().ToLowerInvariant()).Append("\">")
                        .Append(finding.impact.ToString()).Append("</span> <code>").Append(Encode(finding.RuleId))
                        .Append("</code>: ").Append(Encode(finding.Message)).Append("</li>\n");
                }
                html.Append("</ul>\n");
            }
        }

        /// <summary>Appends the "what to fix first" section of the HTML report.</summary>
        /// <param name="html">The page so far.</param>
        /// <param name="groups">The rule groups, most places first.</param>
        private static void AppendHtmlTopFixes(StringBuilder html, IReadOnlyList<RuleGroup> groups)
        {
            if (groups.Count > 0)
            {
                html.Append("<h2>What to fix first</h2>\n<ol>\n");
                int shown = 0;
                for (int i = 0; i < groups.Count && shown < TopRuleCount; i++)
                {
                    shown++;
                    html.Append("<li><code>").Append(Encode(groups[i].ruleId)).Append("</code> (")
                        .Append(groups[i].count.ToString(CultureInfo.InvariantCulture))
                        .Append(groups[i].count == 1 ? " place): " : " places): ")
                        .Append(Encode(groups[i].help)).Append(" <a href=\"").Append(Encode(groups[i].helpUrl))
                        .Append("\">How to fix</a></li>\n");
                }
                html.Append("</ol>\n");
            }
        }

        /// <summary>Appends the per-page sections of the Markdown report.</summary>
        /// <param name="text">The report so far.</param>
        /// <param name="site">The run to report.</param>
        private static void AppendMarkdownPages(StringBuilder text, A11ySiteResult site)
        {
            for (int i = 0; i < site.Pages.Count; i++)
            {
                A11yPageResult page = site.Pages[i];
                text.Append("## ").Append(page.Url).Append("\n\n");
                if (page.Failure != null)
                {
                    text.Append("Could not be read: ").Append(EscapeMarkdown(page.Failure)).Append("\n\n");
                    continue;
                }

                if (page.Findings.Count == 0)
                {
                    text.Append("No problem found by the checks that can run without a browser.\n\n");
                    continue;
                }

                for (int f = 0; f < page.Findings.Count; f++)
                {
                    text.Append("- ").Append(Describe(page.Findings[f])).Append('\n');
                }
                text.Append('\n');
            }
        }

        /// <summary>Appends the site-wide findings section of the Markdown report.</summary>
        /// <param name="text">The report so far.</param>
        /// <param name="site">The run to report.</param>
        private static void AppendMarkdownSiteFindings(StringBuilder text, A11ySiteResult site)
        {
            if (site.SiteFindings.Count > 0)
            {
                text.Append("## The site as a whole\n\n");
                for (int f = 0; f < site.SiteFindings.Count; f++)
                {
                    text.Append("- ").Append(Describe(site.SiteFindings[f])).Append('\n');
                }
                text.Append('\n');
            }
        }

        /// <summary>Appends the "what to fix first" section of the Markdown report.</summary>
        /// <param name="text">The report so far.</param>
        /// <param name="groups">The rule groups, most places first.</param>
        private static void AppendMarkdownTopFixes(StringBuilder text, IReadOnlyList<RuleGroup> groups)
        {
            if (groups.Count > 0)
            {
                text.Append("## What to fix first\n\n");
                int shown = 0;
                for (int i = 0; i < groups.Count && shown < TopRuleCount; i++)
                {
                    shown++;
                    text.Append(shown.ToString(CultureInfo.InvariantCulture)).Append(". **")
                        .Append(groups[i].ruleId).Append("** (").Append(groups[i].count.ToString(CultureInfo.InvariantCulture))
                        .Append(groups[i].count == 1 ? " place): " : " places): ")
                        .Append(EscapeMarkdown(groups[i].help)).Append(" [How to fix](").Append(groups[i].helpUrl).Append(")\n");
                }
                text.Append('\n');
            }
        }

        /// <summary>Orders rule groups by count, most first, then by id, so the report is stable.</summary>
        /// <param name="left">The first group.</param>
        /// <param name="right">The second group.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        private static int CompareGroups(RuleGroup left, RuleGroup right)
        {
            int byCount = right.count.CompareTo(left.count);
            return byCount != 0 ? byCount : string.CompareOrdinal(left.ruleId, right.ruleId);
        }

        /// <summary>Counts the failed findings with one impact.</summary>
        /// <param name="site">The run to read.</param>
        /// <param name="impact">The impact to count.</param>
        /// <returns>The count, or 0 when there is none.</returns>
        private static int Count(A11ySiteResult site, A11yImpact impact)
        {
            int count;
            return site.FailedByImpact.TryGetValue(impact, out count) ? count : 0;
        }

        /// <summary>Writes one line of finding prose for Markdown.</summary>
        /// <param name="finding">The finding to describe.</param>
        /// <returns>The line.</returns>
        private static string Describe(A11yFinding finding)
        {
            return "**" + finding.impact.ToString() + "** `" + finding.RuleId + "` line "
                + finding.line.ToString(CultureInfo.InvariantCulture) + ": " + EscapeMarkdown(finding.Message)
                + " (`" + finding.Path + "`)";
        }

        /// <summary>Escapes text for HTML.</summary>
        /// <param name="value">The text to escape.</param>
        /// <returns>The escaped text.</returns>
        private static string Encode(string value)
        {
            return WebUtility.HtmlEncode(value);
        }

        /// <summary>Escapes the Markdown characters that would change the meaning of a line.</summary>
        /// <param name="value">The text to escape.</param>
        /// <returns>The escaped text.</returns>
        private static string EscapeMarkdown(string value)
        {
            return value.Replace("|", "\\|", StringComparison.Ordinal);
        }

        /// <summary>Groups the failed findings by rule, most places first, then by rule id.</summary>
        /// <param name="site">The run to read.</param>
        /// <returns>The rule groups.</returns>
        private static IReadOnlyList<RuleGroup> GroupRules(A11ySiteResult site)
        {
            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
            IReadOnlyList<A11yFinding> findings = A11yFindings.All(site);
            for (int i = 0; i < findings.Count; i++)
            {
                A11yFinding finding = findings[i];
                if (finding.status != A11yStatus.Failed)
                {
                    continue;
                }

                int count;
                counts.TryGetValue(finding.RuleId, out count);
                counts[finding.RuleId] = count + 1;
            }

            List<RuleGroup> groups = new List<RuleGroup>(counts.Count);
            foreach (KeyValuePair<string, int> entry in counts)
            {
                A11yRule? rule = TryFindRule(entry.Key);
                groups.Add(new RuleGroup(
                    entry.Key,
                    entry.Value,
                    rule == null ? "See the help page for this rule." : rule.Help,
                    rule == null ? Uri.UriSchemeHttps + "://www.w3.org/WAI/WCAG22/quickref/" : rule.HelpUrl));
            }

            groups.Sort(CompareGroups);
            return groups.AsReadOnly();
        }

        /// <summary>The note every report ends with, so no one reads the tool as a certificate.</summary>
        /// <returns>The limitation note.</returns>
        private static string Limitation()
        {
            return "This tool reads the HTML of each page. It finds many WCAG 2.2 AA problems but not all of them: color "
                + "contrast, focus order, keyboard traps, target size and content on hover need a browser and a person. "
                + "Check the site by hand before you call it accessible.";
        }

        /// <summary>The one-sentence summary the three formats share.</summary>
        /// <param name="site">The run to summarize.</param>
        /// <returns>The summary sentence.</returns>
        private static string Summary(A11ySiteResult site)
        {
            int pages = site.pagesAudited;
            int failed = TotalFailed(site);
            StringBuilder summary = new StringBuilder();
            summary.Append(pages.ToString(CultureInfo.InvariantCulture))
                .Append(pages == 1 ? " page checked" : " pages checked");
            if (site.pagesFailed > 0)
            {
                summary.Append(", ").Append(site.pagesFailed.ToString(CultureInfo.InvariantCulture))
                    .Append(" could not be read");
            }
            summary.Append(". ");
            summary.Append(failed.ToString(CultureInfo.InvariantCulture))
                .Append(failed == 1 ? " problem stops someone from using the site" : " problems stop people from using the site");
            summary.Append(". ");
            summary.Append(site.needsReviewCount.ToString(CultureInfo.InvariantCulture))
                .Append(site.needsReviewCount == 1 ? " more thing needs a person to look" : " more things need a person to look");
            summary.Append('.');
            return summary.ToString();
        }

        /// <summary>Counts every failed finding of the run.</summary>
        /// <param name="site">The run to read.</param>
        /// <returns>The count.</returns>
        private static int TotalFailed(A11ySiteResult site)
        {
            int total = 0;
            foreach (KeyValuePair<A11yImpact, int> entry in site.FailedByImpact)
            {
                total += entry.Value;
            }

            return total;
        }

        /// <summary>Finds a rule of the kit by id, or null for an imported axe rule.</summary>
        /// <param name="ruleId">The rule id.</param>
        /// <returns>The rule, or null.</returns>
        private static A11yRule? TryFindRule(string ruleId)
        {
            IReadOnlyList<A11yRule> rules = RuleRegistry.AllRules();
            for (int i = 0; i < rules.Count; i++)
            {
                if (string.Equals(rules[i].Id, ruleId, StringComparison.Ordinal))
                {
                    return rules[i];
                }
            }

            return null;
        }

        /// <summary>Writes one page's findings as text lines.</summary>
        /// <param name="text">The report so far.</param>
        /// <param name="findings">The findings to write.</param>
        private static void WriteTextFindings(StringBuilder text, IReadOnlyList<A11yFinding> findings)
        {
            for (int i = 0; i < findings.Count; i++)
            {
                A11yFinding finding = findings[i];
                text.Append("  line ").Append(finding.line.ToString(CultureInfo.InvariantCulture))
                    .Append(", column ").Append(finding.column.ToString(CultureInfo.InvariantCulture))
                    .Append(" [").Append(finding.impact.ToString().ToLowerInvariant()).Append("] ")
                    .Append(finding.RuleId).Append(": ").Append(finding.Message)
                    .Append(" (").Append(finding.Path).Append(')').Append('\n');
            }
        }

        /// <summary>One rule and how many places it failed in, with its help.</summary>
        private sealed class RuleGroup
        {
            /// <summary>Creates a group.</summary>
            /// <param name="ruleId">The rule id.</param>
            /// <param name="count">How many failed findings it has.</param>
            /// <param name="help">Plain-language help.</param>
            /// <param name="helpUrl">The W3C Understanding page.</param>
            internal RuleGroup(string ruleId, int count, string help, string helpUrl)
            {
                this.ruleId = ruleId;
                this.count = count;
                this.help = help;
                this.helpUrl = helpUrl;
            }

            internal int count { get; }

            internal string help { get; }

            internal string helpUrl { get; }

            internal string ruleId { get; }
        }
    }
}
