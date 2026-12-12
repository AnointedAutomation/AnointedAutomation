// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;
using AnointedAutomation.A11yAudit;
using AnointedAutomation.A11yAudit.Report;
using AnointedAutomation.Optimization.Logging;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #855 and #856: the plain-language report, the JSON and SARIF exports, the baseline and the CI gate. One
    /// fixed run is the input of every test, so the numbers of the four formats can be compared.
    /// </summary>
    public class ReportAndGateTests
    {
        /// <summary>Two pages: one with a critical finding, one with a needs-review finding and a failure.</summary>
        private static readonly A11ySiteResult Site = BuildSite();

        /// <summary>Proves the text report names the site, counts the pages and carries the note about the limits of a static check.</summary>
        [Fact]
        public void Text_NamesTheSiteAndTheLimits()
        {
            string report = A11yReportWriter.ToText(Site);

            Assert.Contains("Accessibility report for https://example.com/", report);
            Assert.Contains("2 pages checked", report);
            Assert.Contains("img-alt", report);
            Assert.Contains("Check the site by hand", report);
        }

        /// <summary>Proves the Markdown report lists the same problems as the text report, so a pull request comment cannot disagree.</summary>
        [Fact]
        public void Markdown_ListsTheSameProblems()
        {
            string report = A11yReportWriter.ToMarkdown(Site);

            Assert.Contains("# Accessibility report for https://example.com/", report);
            Assert.Contains("`img-alt`", report);
            Assert.Contains("| Critical | 1 |", report);
            Assert.Contains("Check the site by hand", report);
        }

        /// <summary>Proves the HTML report is one escaped page that names the problem and its element, so no markup can leak.</summary>
        [Fact]
        public void Html_EscapesTheFindingText()
        {
            string report = A11yReportWriter.ToHtml(Site);

            Assert.StartsWith("<!DOCTYPE html>", report);
            Assert.Contains("impact-critical", report);
            Assert.DoesNotContain("<img src=", report);
            Assert.Contains("&lt;img", report);
        }

        /// <summary>Proves the JSON export carries the counts and the lower-case impact names the npm kit writes.</summary>
        [Fact]
        public void Json_CarriesTheCounts()
        {
            string json = A11yJsonReport.Write(Site);

            using (JsonDocument document = JsonDocument.Parse(json))
            {
                JsonElement root = document.RootElement;
                Assert.Equal("https://example.com/", root.GetProperty("siteUrl").GetString());
                Assert.Equal(2, root.GetProperty("pagesAudited").GetInt32());
                Assert.Equal(1, root.GetProperty("failedByImpact").GetProperty("critical").GetInt32());
                Assert.Equal(1, root.GetProperty("needsReviewCount").GetInt32());
                Assert.Equal("failed", root.GetProperty("pages")[0].GetProperty("findings")[0].GetProperty("status").GetString());
            }
        }

        /// <summary>Proves the SARIF export is 2.1.0 with one result per finding and an error level for a serious problem.</summary>
        [Fact]
        public void Sarif_WritesOneResultPerFinding()
        {
            string sarif = A11ySarifExport.Write(Site);

            using (JsonDocument document = JsonDocument.Parse(sarif))
            {
                JsonElement root = document.RootElement;
                Assert.Equal("2.1.0", root.GetProperty("version").GetString());
                JsonElement results = root.GetProperty("runs")[0].GetProperty("results");
                Assert.Equal(2, results.GetArrayLength());
                Assert.Equal("error", results[0].GetProperty("level").GetString());
                Assert.Equal("note", results[1].GetProperty("level").GetString());
            }
        }

        /// <summary>Proves a baseline survives a round trip, so a committed baseline file keeps accepting the same problems.</summary>
        [Fact]
        public void Baseline_RoundTrips()
        {
            A11yFinding finding = Site.Pages[0].Findings[0];
            A11yBaseline baseline = A11yBaseline.FromResult(Site);

            A11yBaseline reloaded = A11yBaseline.Parse(baseline.ToJson());

            Assert.Equal(1, reloaded.Count);
            Assert.True(reloaded.Contains(finding));
        }

        /// <summary>Proves the gate fails on a new problem and passes when the baseline accepts it.</summary>
        [Fact]
        public void Gate_FailsOnANewProblemAndPassesWithTheBaseline()
        {
            A11yGateResult withoutBaseline = A11yGate.Evaluate(Site, A11yImpact.Serious, 0, null);
            A11yGateResult withBaseline = A11yGate.Evaluate(
                Site,
                A11yImpact.Serious,
                0,
                A11yBaseline.FromResult(Site));

            Assert.False(withoutBaseline.passed);
            Assert.Equal(1, withoutBaseline.newFailed);
            Assert.True(withBaseline.passed);
            Assert.Equal(1, withBaseline.acceptedByBaseline);
        }

        /// <summary>
        /// Proves the gate reports the score and a count threshold is a floor: this run has one problem, so a threshold
        /// of 1 passes it and a threshold of 0 fails it.
        /// </summary>
        [Fact]
        public void Gate_HonoursTheThreshold()
        {
            Assert.Equal(95, A11yGate.Evaluate(Site, null, 0, null).score);
            Assert.True(A11yGate.Evaluate(Site, null, 1, null).passed);
            Assert.False(A11yGate.Evaluate(Site, null, 0, null).passed);
        }

        /// <summary>Proves a needs-review finding never fails the gate, because only a person can decide it.</summary>
        [Fact]
        public void Gate_IgnoresNeedsReview()
        {
            A11yGateResult gate = A11yGate.Evaluate(Site, A11yImpact.Minor, 0, null);

            Assert.Equal(1, gate.needsReview);
            Assert.Equal(1, gate.failed);
            Assert.False(gate.passed);
        }

        /// <summary>Proves a call that gives no impact threshold passes when its count threshold allows the problems.</summary>
        [Fact]
        public void Gate_WithoutAnImpactThreshold_Passes()
        {
            A11yGateResult gate = A11yGate.Evaluate(Site, null, 1, null);

            Assert.True(gate.passed);
            Assert.Null(gate.failOn);
            Assert.Equal(1, gate.failUnder);
        }

        /// <summary>
        /// Proves a run whose every page failed to load fails the gate, so a site the audit could not reach never reads as
        /// a clean site, whatever the fail-under threshold says.
        /// </summary>
        [Fact]
        public void Gate_FailsWhenNoPageWasRead()
        {
            A11ySiteResult unread = new A11ySiteResult(
                "https://example.com/",
                new[]
                {
                    new A11yPageResult(
                        "https://example.com/",
                        null,
                        null,
                        null,
                        0,
                        false,
                        "The request failed.",
                        Array.Empty<A11yFinding>())
                },
                Array.Empty<A11yFinding>(),
                0,
                0);

            A11yGateResult gate = A11yGate.Evaluate(unread, null, 100, null);

            Assert.True(gate.readNothing);
            Assert.Equal(0, gate.pagesRead);
            Assert.False(gate.passed);
        }

        /// <summary>Proves the gate counts the pages a run read, so the summary can say how many pages were audited.</summary>
        [Fact]
        public void Gate_CountsThePagesItRead()
        {
            A11yGateResult gate = A11yGate.Evaluate(Site, null, 1, null);

            Assert.Equal(2, gate.pagesRead);
            Assert.False(gate.readNothing);
            Assert.True(gate.passed);
        }

        /// <summary>Proves a baseline of another version is refused, so an old file cannot silently accept nothing.</summary>
        [Fact]
        public void Baseline_WrongVersion_Throws()
        {
            Assert.Throws<ArgumentException>(() => A11yBaseline.Parse("{\"version\": 9, \"fingerprints\": []}"));
        }

        /// <summary>Proves invalid baseline JSON reaches the log at Warning before the parse rethrows, so no catch hides the failure.</summary>
        [Fact]
        public void Baseline_InvalidJson_LogsAWarningBeforeItThrows()
        {
            List<LogMessage> seen = new List<LogMessage>();
            LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                lock (seen)
                {
                    seen.Add(e.Log);
                }
            };
            LogMessage.LogAdded += handler;
            try
            {
                Assert.Throws<ArgumentException>(() => A11yBaseline.Parse("{ not json"));
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }

            LogMessage warning = Assert.Single(seen, log => log.messageType == MessageType.Warning
                && log.Message != null
                && log.Message.Contains("A11yBaseline.Parse", StringComparison.Ordinal));
            Assert.NotNull(warning.Message);
        }

        /// <summary>Builds the fixed run the tests read: one critical image finding and one needs-review target-size finding.</summary>
        /// <returns>The site result.</returns>
        private static A11ySiteResult BuildSite()
        {
            A11yFinding critical = new A11yFinding(
                "img-alt",
                A11yStatus.Failed,
                A11yImpact.Critical,
                "https://example.com/",
                "html > body > img:nth-of-type(1)",
                "<img src=\"logo.png\">",
                "This image has no alt text (logo.png). Screen readers announce the file name or nothing at all.",
                2,
                1,
                A11ySource.Native);
            A11yFinding review = new A11yFinding(
                "target-size",
                A11yStatus.NeedsReview,
                A11yImpact.Serious,
                "https://example.com/about",
                "html > body > main:nth-of-type(1) > a:nth-of-type(1)",
                "<a href=\"/x\">X</a>",
                "Check that every link and button is at least 24 by 24 CSS pixels. HTML alone cannot measure the size.",
                3,
                1,
                A11ySource.Native);

            List<A11yPageResult> pages = new List<A11yPageResult>
            {
                new A11yPageResult("https://example.com/", "https://example.com/", 200, "text/html", 120, false, null, new[] { critical }),
                new A11yPageResult("https://example.com/about", "https://example.com/about", 200, "text/html", 90, false, null, new[] { review })
            };

            return new A11ySiteResult("https://example.com/", pages, Array.Empty<A11yFinding>(), 0, 0);
        }
    }
}
