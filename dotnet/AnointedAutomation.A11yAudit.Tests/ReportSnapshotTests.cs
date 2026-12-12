// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using AnointedAutomation.A11yAudit;
using AnointedAutomation.A11yAudit.Report;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #855: the three renderers format one report model, so each site gives the same content in HTML, Markdown
    /// and plain text. The fixtures were generated once from this code and reviewed by eye for jargon; a change to a
    /// sentence, an order or a section shows up here instead of reaching a church secretary.
    /// </summary>
    public class ReportSnapshotTests
    {
        /// <summary>The folder the expected reports live in, copied next to the test assembly at build time.</summary>
        private static readonly string FixtureFolder = Path.Combine(AppContext.BaseDirectory, "Fixtures", "reports");

        /// <summary>
        /// Proves a site with no findings reads the same three ways: the verdict says the tool found nothing, no page
        /// carries a problem, and both clean pages are listed in one line.
        /// </summary>
        [Fact]
        public void CleanSite_MatchesSnapshot()
        {
            A11yReport report = A11yReportBuilder.Build(ReportTestSites.Clean(), ReportTestSites.GeneratedOn);

            AssertSame("clean.html", A11yReportRenderer.ToHtml(report));
            AssertSame("clean.md", A11yReportRenderer.ToMarkdown(report));
            AssertSame("clean.txt", A11yReportRenderer.ToText(report));
        }

        /// <summary>
        /// Proves a site with a finding of each impact reads the same three ways: four impact counts, four top fixes in
        /// rank order and one page section with four problems, each with who it affects and its developer line.
        /// </summary>
        [Fact]
        public void EachImpactLevel_MatchesSnapshot()
        {
            A11yReport report = A11yReportBuilder.Build(ReportTestSites.EachImpact(), ReportTestSites.GeneratedOn);

            AssertSame("each-impact.html", A11yReportRenderer.ToHtml(report));
            AssertSame("each-impact.md", A11yReportRenderer.ToMarkdown(report));
            AssertSame("each-impact.txt", A11yReportRenderer.ToText(report));
        }

        /// <summary>
        /// Proves a site whose only items need a person reads the same three ways: the verdict says nothing testable
        /// failed, the page is not called clean, and both items appear only under what the tool cannot check.
        /// </summary>
        [Fact]
        public void OnlyNeedsReview_MatchesSnapshot()
        {
            A11yReport report = A11yReportBuilder.Build(ReportTestSites.OnlyNeedsReview(), ReportTestSites.GeneratedOn);

            AssertSame("needs-review.html", A11yReportRenderer.ToHtml(report));
            AssertSame("needs-review.md", A11yReportRenderer.ToMarkdown(report));
            AssertSame("needs-review.txt", A11yReportRenderer.ToText(report));
        }

        /// <summary>
        /// Proves the SARIF writer writes the bytes the npm kit compares against: one snapshot per fixed site, so a change
        /// to a level, a location or an escape on either side fails a test.
        /// </summary>
        [Fact]
        public void Sarif_MatchesSnapshot()
        {
            AssertSame("clean.sarif", A11ySarifExport.Write(ReportTestSites.Clean()));
            AssertSame("each-impact.sarif", A11ySarifExport.Write(ReportTestSites.EachImpact()));
            AssertSame("needs-review.sarif", A11ySarifExport.Write(ReportTestSites.OnlyNeedsReview()));
        }

        /// <summary>Compares one rendering with its fixture file, so a difference names the file.</summary>
        /// <param name="fileName">The fixture file name.</param>
        /// <param name="rendered">The rendering to compare.</param>
        private static void AssertSame(string fileName, string rendered)
        {
            string path = Path.Combine(FixtureFolder, fileName);
            Assert.True(File.Exists(path), "The expected report is missing: " + path);

            string expected = File.ReadAllText(path).Replace("\r\n", "\n", StringComparison.Ordinal);
            Assert.Equal(expected, rendered);
        }
    }
}
