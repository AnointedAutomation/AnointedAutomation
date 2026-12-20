// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using AnointedAutomation.A11yAudit;
using AnointedAutomation.A11yAudit.Axe;
using AnointedAutomation.Optimization.Logging;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #854: the axe-core JSON import. The kit reads the JSON an axe run on the user's machine wrote, maps it to
    /// the kit's findings and merges them into one report, and it never ships or copies axe-core. Every fixture here is
    /// hand-written in axe's result shape, so no axe test data is in this repository.
    /// </summary>
    public class AxeImportTests
    {
        /// <summary>The URL the single-result fixture was run on.</summary>
        private const string SiteUrl = "https://example.com/";

        /// <summary>
        /// Proves an axe finding that duplicates a native finding on the same element becomes one finding with source
        /// Both, so the report lists the problem once and says both checks found it.
        /// </summary>
        [Fact]
        public void Merge_DuplicateOfNative_SingleFindingSourceBoth()
        {
            A11ySiteResult merged = MergeDuplicate();

            A11yFinding finding = Assert.Single(
                merged.Pages[0].Findings,
                entry => string.Equals(entry.RuleId, "img-alt", StringComparison.Ordinal));
            Assert.Equal(A11ySource.Both, finding.source);
            Assert.DoesNotContain(merged.Pages[0].Findings, entry => string.Equals(entry.RuleId, "axe/image-alt", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves a merge that has one duplicate and one new axe finding marks the duplicate Both and adds the new one,
        /// so one import updates an existing page without dropping either problem.
        /// </summary>
        [Fact]
        public void Merge_MixedFindings_AddsUnmatchedAndMarksDuplicateBoth()
        {
            string html = File.ReadAllText(Fixture("duplicate-with-native.html"));
            IReadOnlyList<A11yFinding> native = A11yEngine.EvaluatePage(html, new PageContext(SiteUrl, false));
            A11ySiteResult site = Site(SiteUrl, native);
            const string json = """
            {
              "url": "https://example.com/",
              "violations": [
                {
                  "id": "image-alt",
                  "impact": "critical",
                  "tags": ["wcag2a", "wcag111"],
                  "help": "Images need a short text alternative.",
                  "helpUrl": "https://example.com/axe/image-alt",
                  "nodes": [
                    {
                      "html": "<img src=\"x.png\">",
                      "target": ["main > img"],
                      "failureSummary": "Element has no alt attribute"
                    }
                  ]
                },
                {
                  "id": "color-contrast",
                  "impact": "serious",
                  "tags": ["wcag2aa", "wcag143"],
                  "help": "Text must contrast enough with its background.",
                  "helpUrl": "https://example.com/axe/color-contrast",
                  "nodes": [
                    {
                      "html": "<p class=\"muted\">Grey text</p>",
                      "target": ["main > p.muted"],
                      "failureSummary": "Contrast 2.1:1 is below 4.5:1"
                    }
                  ]
                }
              ],
              "incomplete": []
            }
            """;

            A11ySiteResult merged = AxeResultsImporter.Merge(site, new[] { ParseJson(json) });

            A11yFinding duplicate = Assert.Single(merged.Pages[0].Findings, entry => string.Equals(entry.RuleId, "img-alt", StringComparison.Ordinal));
            Assert.Equal(A11ySource.Both, duplicate.source);
            A11yFinding added = Assert.Single(merged.Pages[0].Findings, entry => string.Equals(entry.RuleId, "axe/color-contrast", StringComparison.Ordinal));
            Assert.Equal(A11ySource.Axe, added.source);
        }

        /// <summary>Proves two merges of the same files give the same order, so a report and a gate see the same run twice.</summary>
        [Fact]
        public void Merge_TwoRuns_IdenticalOrder()
        {
            A11ySiteResult site = Site(SiteUrl, Array.Empty<A11yFinding>());
            IReadOnlyList<AxePageResults> imports = Parse("array.json");

            IReadOnlyList<string> first = Sequence(AxeResultsImporter.Merge(site, imports));
            IReadOnlyList<string> second = Sequence(AxeResultsImporter.Merge(site, imports));

            Assert.Equal(new[] { "axe/image-alt|main > img|Axe", "axe/resize-text|main > p|Axe" }, first);
            Assert.Equal(first, second);
        }

        /// <summary>Proves an axe result for a page the crawl did not read is added as a new page, so its problems still appear.</summary>
        [Fact]
        public void Merge_UnknownPage_AddedAsNewPage()
        {
            A11ySiteResult site = Site("https://example.com/", Array.Empty<A11yFinding>());

            A11ySiteResult merged = AxeResultsImporter.Merge(site, Parse("array.json"));

            Assert.Equal(2, merged.pagesAudited);
            Assert.Equal("https://example.com/about", merged.Pages[1].Url);
            Assert.Single(merged.Pages[1].Findings, entry => string.Equals(entry.RuleId, "axe/resize-text", StringComparison.Ordinal));
        }

        /// <summary>Proves an array of results gives one page result per page, in file order, so two runs read the same sequence.</summary>
        [Fact]
        public void Parse_Array_OneResultPerPage()
        {
            IReadOnlyList<AxePageResults> pages = Parse("array.json");

            Assert.Equal(2, pages.Count);
            Assert.Equal(SiteUrl, pages[0].Url);
            Assert.Equal("https://example.com/about", pages[1].Url);
        }

        /// <summary>Proves a best-practice result with no WCAG tag is kept, with no criterion and no conformance level.</summary>
        [Fact]
        public void Parse_BestPracticeOnly_KeptWithNoCriteria()
        {
            AxePageResults page = Single(Parse("best-practice.json"));

            A11yFinding finding = Assert.Single(page.Findings);
            Assert.Equal("axe/region", finding.RuleId);

            A11yRule rule = Assert.Single(page.ImportedRules);
            Assert.Empty(rule.Criteria);
            Assert.Equal(A11yLevel.None, rule.level);
        }

        /// <summary>Proves an incomplete item becomes a NeedsReview finding, so a check axe could not decide asks a person.</summary>
        [Fact]
        public void Parse_Incomplete_BecomesNeedsReview()
        {
            AxePageResults page = Single(Parse("single.json"));

            A11yFinding finding = Assert.Single(
                page.Findings,
                entry => string.Equals(entry.RuleId, "axe/scrollable-region-focusable", StringComparison.Ordinal));
            Assert.Equal(A11yStatus.NeedsReview, finding.status);
            Assert.Equal(A11yImpact.Serious, finding.impact);
        }

        /// <summary>Proves malformed JSON reaches the log at Warning, with the exception, before the import rethrows it.</summary>
        [Fact]
        public void Parse_Malformed_LogsAWarningWithTheExceptionBeforeItThrows()
        {
            string path = Fixture("malformed.json");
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
                Assert.Throws<AxeImportException>(() => AxeResultsImporter.Parse(File.ReadAllText(path), path));
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }

            LogMessage warning = Assert.Single(seen, log => log.messageType == MessageType.Warning
                && log.Message != null
                && log.Message.Contains("malformed.json", StringComparison.Ordinal));
            Assert.NotNull(warning.ExceptionType);
            Assert.Contains("JsonReaderException", warning.ExceptionType, StringComparison.Ordinal);
        }

        /// <summary>Proves malformed JSON fails with the file name, the line and the byte, instead of reading as no findings.</summary>
        [Fact]
        public void Parse_Malformed_ThrowsWithLineAndByte()
        {
            string path = Fixture("malformed.json");

            AxeImportException exception = Assert.Throws<AxeImportException>(() => AxeResultsImporter.Parse(File.ReadAllText(path), path));

            Assert.Contains("malformed.json", exception.Message);
            Assert.Contains("line ", exception.Message);
            Assert.Contains("byte ", exception.Message);
        }

        /// <summary>
        /// Proves an unknown axe id with no impact becomes a Minor finding whose message says axe gave no impact, so the
        /// report never invents a severity or hides that axe did not name one.
        /// </summary>
        [Fact]
        public void Parse_NullImpactUnknownId_MinorWithNote()
        {
            AxePageResults page = Single(Parse("best-practice.json"));

            A11yFinding finding = Assert.Single(page.Findings);
            Assert.Equal(A11yImpact.Minor, finding.impact);
            Assert.EndsWith(" (axe gave no impact)", finding.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves a rule with no nodes array, or with a non-array nodes value, is still registered but adds no
        /// findings, so an axe rule without selectors cannot silently drop the rule itself.
        /// </summary>
        [Fact]
        public void Parse_RuleWithoutNodes_RegistersRuleAndAddsNoFindings()
        {
            const string json = """
            {
              "url": "https://example.com/",
              "violations": [
                {
                  "id": "image-alt",
                  "impact": "critical",
                  "tags": ["wcag2a", "wcag111"],
                  "help": "Images need a short text alternative.",
                  "helpUrl": "https://example.com/axe/image-alt"
                },
                {
                  "id": "label",
                  "impact": "serious",
                  "tags": ["wcag2a", "wcag131"],
                  "help": "Form controls need a label.",
                  "helpUrl": "https://example.com/axe/label",
                  "nodes": {}
                }
              ],
              "incomplete": []
            }
            """;

            AxePageResults page = Single(AxeResultsImporter.Parse(json, "inline.json"));

            Assert.Empty(page.Findings);
            Assert.Equal(2, page.ImportedRules.Count);
            Assert.Contains(page.ImportedRules, rule => string.Equals(rule.Id, "axe/image-alt", StringComparison.Ordinal));
            Assert.Contains(page.ImportedRules, rule => string.Equals(rule.Id, "axe/label", StringComparison.Ordinal));
        }

        /// <summary>Proves a violation becomes a Failed finding that names its rule, criterion, level and source.</summary>
        [Fact]
        public void Parse_SingleResult_ViolationBecomesFailed()
        {
            AxePageResults page = Single(Parse("single.json"));

            A11yFinding finding = Assert.Single(page.Findings, entry => string.Equals(entry.RuleId, "axe/color-contrast", StringComparison.Ordinal));
            Assert.Equal(A11yStatus.Failed, finding.status);
            Assert.Equal(A11yImpact.Serious, finding.impact);
            Assert.Equal(A11ySource.Axe, finding.source);
            Assert.Equal(SiteUrl, finding.PageUrl);
            Assert.Equal("main > p.muted", finding.Path);
            Assert.Equal(1, finding.line);
            Assert.Equal(1, finding.column);
            Assert.Equal("Fix any of the following:", finding.Message);

            A11yRule rule = Assert.Single(page.ImportedRules, entry => string.Equals(entry.Id, "axe/color-contrast", StringComparison.Ordinal));
            Assert.Equal(new[] { "1.4.3" }, rule.Criteria);
            Assert.Equal(A11yLevel.AA, rule.level);
        }

        /// <summary>Proves the wcag1410 tag maps to criterion 1.4.10, so a four-digit tag is not read as 1.4.1.</summary>
        [Fact]
        public void Parse_Wcag1410Tag_MapsTo1_4_10()
        {
            IReadOnlyList<AxePageResults> pages = Parse("array.json");

            A11yRule rule = Assert.Single(
                pages[1].ImportedRules,
                entry => string.Equals(entry.Id, "axe/resize-text", StringComparison.Ordinal));
            Assert.Equal(new[] { "1.4.10" }, rule.Criteria);
            Assert.Equal(A11yLevel.AA, rule.level);
        }

        /// <summary>
        /// Proves the WCAG tag matcher carries a bounded timeout, so a hostile tag cannot stall an import even
        /// though this simple anchored pattern cannot reach the bound on its own.
        /// </summary>
        [Fact]
        public void Parse_WcagTag_HasBoundedMatchTimeout()
        {
            Assert.Equal(AxeResultsImporter.TagMatchTimeout, AxeResultsImporter.WcagTag.MatchTimeout);
            Assert.NotEqual(Regex.InfiniteMatchTimeout, AxeResultsImporter.WcagTag.MatchTimeout);
            Assert.True(AxeResultsImporter.WcagTag.MatchTimeout > TimeSpan.Zero);
        }

        /// <summary>
        /// Proves a WCAG tag with three or four digits maps to its criterion, while two-digit, non-numeric and
        /// non-WCAG tags do not match, so a bad tag cannot invent a success criterion.
        /// </summary>
        [Fact]
        public void Parse_WcagTag_SuccessAndNoMatch_MapsMatchingTagsAndIgnoresOthers()
        {
            const string json = """
            {
              "url": "https://example.com/",
              "violations": [
                {
                  "id": "color-contrast",
                  "impact": "serious",
                  "tags": ["wcag143", "wcag12", "wcag143x", "wcag22aa"],
                  "help": "Text must contrast enough with its background.",
                  "helpUrl": "https://example.com/axe/color-contrast",
                  "nodes": [
                    {
                      "html": "<p class=\"muted\">Grey text</p>",
                      "target": ["main > p.muted"],
                      "failureSummary": "Fix any of the following:"
                    }
                  ]
                }
              ],
              "incomplete": []
            }
            """;

            AxePageResults page = Single(AxeResultsImporter.Parse(json, "inline.json"));
            A11yRule rule = Assert.Single(page.ImportedRules);

            Assert.Equal(new[] { "1.4.3" }, rule.Criteria);
        }

        /// <summary>Finds one axe fixture in the test output.</summary>
        /// <param name="name">The fixture file name.</param>
        /// <returns>The path.</returns>
        /// <exception cref="InvalidOperationException">The build did not copy the fixture.</exception>
        private static string Fixture(string name)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "fixtures", "axe", name);
            if (!File.Exists(path))
            {
                throw new InvalidOperationException("The axe fixture was not copied to the test output: " + path);
            }

            return path;
        }

        /// <summary>Merges the duplicate fixture into its page.</summary>
        /// <returns>The merged site.</returns>
        private static A11ySiteResult MergeDuplicate()
        {
            string path = Fixture("duplicate-with-native.html");
            string html = File.ReadAllText(path);
            IReadOnlyList<A11yFinding> native = A11yEngine.EvaluatePage(html, new PageContext(SiteUrl, false));
            A11ySiteResult site = Site(SiteUrl, native);
            return AxeResultsImporter.Merge(site, Parse("duplicate-with-native.json"));
        }

        /// <summary>Parses one fixture.</summary>
        /// <param name="name">The fixture file name.</param>
        /// <returns>The page results.</returns>
        private static IReadOnlyList<AxePageResults> Parse(string name)
        {
            string path = Fixture(name);
            return AxeResultsImporter.Parse(File.ReadAllText(path), path);
        }

        /// <summary>Parses one inline JSON document.</summary>
        /// <param name="json">The JSON text.</param>
        /// <returns>The page results.</returns>
        private static AxePageResults ParseJson(string json)
        {
            return Single(AxeResultsImporter.Parse(json, "inline.json"));
        }

        /// <summary>Writes the rule, path and source of every finding of every page, so two merges can be compared.</summary>
        /// <param name="site">The merged site.</param>
        /// <returns>The sequence.</returns>
        private static IReadOnlyList<string> Sequence(A11ySiteResult site)
        {
            List<string> sequence = new List<string>();
            for (int p = 0; p < site.Pages.Count; p++)
            {
                for (int f = 0; f < site.Pages[p].Findings.Count; f++)
                {
                    A11yFinding finding = site.Pages[p].Findings[f];
                    sequence.Add(finding.RuleId + "|" + finding.Path + "|" + finding.source);
                }
            }

            return sequence.AsReadOnly();
        }

        /// <summary>Asserts that one fixture holds one page and returns it.</summary>
        /// <param name="pages">The page results.</param>
        /// <returns>The one page.</returns>
        private static AxePageResults Single(IReadOnlyList<AxePageResults> pages)
        {
            return Assert.Single(pages);
        }

        /// <summary>Builds a site result with one page and no site findings.</summary>
        /// <param name="url">The page URL.</param>
        /// <param name="findings">The page findings.</param>
        /// <returns>The site result.</returns>
        private static A11ySiteResult Site(string url, IReadOnlyList<A11yFinding> findings)
        {
            IReadOnlyList<A11yPageResult> pages = new A11yPageResult[]
            {
                new A11yPageResult(url, url, 200, "text/html", 0, false, null, findings)
            };
            return new A11ySiteResult(url, pages, Array.Empty<A11yFinding>(), 0, 0);
        }
    }
}
