// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #855: the HTML report is itself accessible, so the tool does not hand a site owner a document that fails
    /// the rules it reports. The engine runs over the generated document and must find no failure.
    /// </summary>
    public class ReportSelfAuditTests
    {
        /// <summary>
        /// Proves the generated HTML document passes the kit's own rules with zero failed findings, and carries the
        /// structure those rules need before they are even registered: a language, one main area, one first heading, a
        /// skip link and no script or image.
        /// </summary>
        [Fact]
        public void HtmlReport_PassesOwnRules()
        {
            A11yReport report = A11yReportBuilder.Build(ReportTestSites.EachImpact(), ReportTestSites.GeneratedOn);

            string html = A11yReportRenderer.ToHtml(report);

            IReadOnlyList<A11yFinding> findings = A11yEngine.EvaluatePage(
                html,
                new PageContext("https://example.com/report.html", false));

            for (int i = 0; i < findings.Count; i++)
            {
                Assert.True(
                    findings[i].status != A11yStatus.Failed,
                    "The report fails its own rule '" + findings[i].RuleId + "': " + findings[i].Message);
            }

            Assert.StartsWith("<!DOCTYPE html>\n<html lang=\"en\">", html, StringComparison.Ordinal);
            Assert.Equal(1, CountOf(html, "<main id=\"main\">"));
            Assert.Equal(1, CountOf(html, "<h1>"));
            Assert.Contains("href=\"#main\"", html, StringComparison.Ordinal);
            Assert.DoesNotContain("<script", html, StringComparison.Ordinal);
            Assert.DoesNotContain("<img", html, StringComparison.Ordinal);
            Assert.Contains("<h2>What this tool cannot check</h2>", html, StringComparison.Ordinal);
        }

        /// <summary>Counts how many times a value appears in a text.</summary>
        /// <param name="text">The text to search.</param>
        /// <param name="value">The value to count.</param>
        /// <returns>The number of occurrences.</returns>
        private static int CountOf(string text, string value)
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
