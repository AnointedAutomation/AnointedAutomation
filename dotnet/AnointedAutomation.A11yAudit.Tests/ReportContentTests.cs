// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.A11yAudit;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #855: the content rules of the report, independent of its formatting: the same items in all three formats,
    /// the ranking of the top fixes, the singular wording of the verdict, and the escaping of user text.
    /// </summary>
    public class ReportContentTests
    {
        /// <summary>
        /// Proves the three formats carry the same number of fix steps, so a person who reads the HTML, the Markdown or
        /// the text sees the same problems and no format quietly drops one.
        /// </summary>
        [Fact]
        public void SameSite_AllThreeFormatsHaveSameItems()
        {
            A11yReport report = A11yReportBuilder.Build(ReportTestSites.EachImpact(), ReportTestSites.GeneratedOn);

            int html = Count(A11yReportRenderer.ToHtml(report), "How to fix:");
            int markdown = Count(A11yReportRenderer.ToMarkdown(report), "How to fix:");
            int text = Count(A11yReportRenderer.ToText(report), "How to fix:");

            Assert.Equal(4, html);
            Assert.Equal(html, markdown);
            Assert.Equal(html, text);
        }

        /// <summary>
        /// Proves the top fixes rank by impact times places divided by ease, and that a tie falls back to the rule id,
        /// so two sites with the same findings always show the same order.
        /// </summary>
        [Fact]
        public void TopFixes_RankedByScoreThenId()
        {
            A11yReport report = A11yReportBuilder.Build(ReportTestSites.TiedFixes(), ReportTestSites.GeneratedOn);

            Assert.Equal(2, report.TopFixes.Count);
            Assert.Equal("area-alt", report.TopFixes[0].RuleId);
            Assert.Equal(1, report.TopFixes[0].occurrences);
            Assert.Equal("aria-valid-attr", report.TopFixes[1].RuleId);
            Assert.Equal(3, report.TopFixes[1].occurrences);
        }

        /// <summary>
        /// Proves the verdict speaks about one problem in the singular and says it is not urgent, because a wrong plural
        /// is the first thing a reader notices.
        /// </summary>
        [Fact]
        public void Verdict_SingularForms()
        {
            A11yReport report = A11yReportBuilder.Build(ReportTestSites.OneMinor(), ReportTestSites.GeneratedOn);

            Assert.Equal(
                "Your site has 1 problem that makes it hard for some visitors to use; it is not urgent.",
                report.Verdict);
        }

        /// <summary>
        /// Proves the place of a finding reads the element's own words first, then the heading above it, then its HTML,
        /// each behind the label the spec names, so a content owner reads words and not markup wherever words exist.
        /// </summary>
        [Fact]
        public void Where_UsesElementTextThenHeadingThenSnippet()
        {
            A11yReport report = A11yReportBuilder.Build(ReportTestSites.WhereOrder(), ReportTestSites.GeneratedOn);

            Assert.Equal("Where: Give", report.Pages[0].Items[0].Where);
            Assert.Equal("Where: Our team", report.Pages[0].Items[1].Where);
            Assert.Equal("Where: <input type=\"email\" name=\"email\">", report.Pages[0].Items[2].Where);
        }

        /// <summary>
        /// Proves a snippet that carries a script tag reaches the HTML report escaped, so a page cannot inject markup or
        /// code into the report a person opens.
        /// </summary>
        [Fact]
        public void UserText_HtmlEscaped()
        {
            A11yReport report = A11yReportBuilder.Build(ReportTestSites.ScriptInSnippet(), ReportTestSites.GeneratedOn);

            string html = A11yReportRenderer.ToHtml(report);

            Assert.DoesNotContain("<script", html, StringComparison.Ordinal);
            Assert.Contains("&lt;script&gt;", html, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves a Markdown report escapes the characters user text can carry, so a snippet cannot turn into a heading,
        /// an emphasis or a table cell.
        /// </summary>
        [Fact]
        public void UserText_MarkdownEscaped()
        {
            A11yReport report = A11yReportBuilder.Build(ReportTestSites.ScriptInSnippet(), ReportTestSites.GeneratedOn);

            string markdown = A11yReportRenderer.ToMarkdown(report);

            Assert.Contains("\\<script\\>", markdown, StringComparison.Ordinal);
        }

        /// <summary>Counts the non-overlapping occurrences of a text.</summary>
        /// <param name="text">The text to search.</param>
        /// <param name="value">The value to count.</param>
        /// <returns>The number of occurrences.</returns>
        private static int Count(string text, string value)
        {
            int count = 0;
            int index = text.IndexOf(value, StringComparison.Ordinal);
            while (index >= 0)
            {
                count++;
                index = text.IndexOf(value, index + value.Length, StringComparison.Ordinal);
            }

            return count;
        }
    }
}
