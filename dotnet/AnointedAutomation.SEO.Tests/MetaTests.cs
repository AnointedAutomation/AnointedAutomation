// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.SEO;
using AnointedAutomation.SEO.Meta;
using Xunit;

namespace AnointedAutomation.SEO.Tests
{
    /// <summary>Covers #695: the meta and head tag checker.</summary>
    public class MetaTests
    {
        private static string Document(string head)
        {
            return "<!doctype html><html lang=\"en\"><head>" + head + "</head><body></body></html>";
        }

        [Fact]
        public void MissingTitleIsAnError()
        {
            SeoReport report = new MetaChecker().Check(Document("<meta name=\"description\" content=\"A description long enough to pass the minimum length check in this test case.\" />"));

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "meta.title.missing", StringComparison.Ordinal));
            Assert.False(report.Passed);
            Assert.Equal(1, report.ErrorCount);
        }

        [Fact]
        public void LongTitleWarns()
        {
            string title = new string('a', 80);
            SeoReport report = new MetaChecker().Check(Document("<title>" + title + "</title>"));

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "meta.title.long", StringComparison.Ordinal));
        }

        [Fact]
        public void ShortTitleWarns()
        {
            SeoReport report = new MetaChecker().Check(Document("<title>Hi</title>"));

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "meta.title.short", StringComparison.Ordinal));
        }

        [Fact]
        public void ConflictingCanonicalsAreAnError()
        {
            string head = "<title>A page title that is long enough</title>"
                + "<link rel=\"canonical\" href=\"https://example.com/a\" />"
                + "<link rel=\"canonical\" href=\"https://example.com/b\" />";
            SeoReport report = new MetaChecker().Check(Document(head), "https://example.com/a");

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "meta.canonical.conflict", StringComparison.Ordinal));
            Assert.False(report.Passed);
        }

        [Fact]
        public void RelativeCanonicalWarns()
        {
            string head = "<title>A page title that is long enough</title>"
                + "<link rel=\"canonical\" href=\"/a\" />";
            SeoReport report = new MetaChecker().Check(Document(head), "https://example.com/a");

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "meta.canonical.relative", StringComparison.Ordinal));
        }

        [Fact]
        public void MissingCanonicalWarns()
        {
            SeoReport report = new MetaChecker().Check(Document("<title>A page title that is long enough</title>"));

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "meta.canonical.missing", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves a root canonical written without the trailing slash names the same URL as the page with it,
        /// so no <c>meta.canonical.other</c> finding is raised.
        /// </summary>
        [Fact]
        public void RootCanonicalWithoutTrailingSlashMatchesThePage()
        {
            string head = "<title>A decent page title that is long enough ok</title>"
                + "<link rel=\"canonical\" href=\"https://example.com\" />";
            SeoReport report = new MetaChecker().Check(Document(head), "https://example.com/");

            Assert.DoesNotContain(report.Findings, finding => string.Equals(finding.Code, "meta.canonical.other", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves the root-slash tolerance does not hide a real mismatch: a canonical naming another page is
        /// still reported as <c>meta.canonical.other</c>.
        /// </summary>
        [Fact]
        public void CanonicalOnAnotherPageIsStillReported()
        {
            string head = "<title>A decent page title that is long enough ok</title>"
                + "<link rel=\"canonical\" href=\"https://example.com/elsewhere\" />";
            SeoReport report = new MetaChecker().Check(Document(head), "https://example.com/");

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "meta.canonical.other", StringComparison.Ordinal));
        }

        [Fact]
        public void IncompleteOpenGraphWarns()
        {
            string head = "<title>A page title that is long enough</title>"
                + "<meta property=\"og:title\" content=\"Only the title\" />";
            SeoReport report = new MetaChecker().Check(Document(head));

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "meta.og.incomplete", StringComparison.Ordinal));
        }

        [Fact]
        public void NoIndexIsReportedWithoutFailing()
        {
            string head = "<title>A page title that is long enough</title>"
                + "<meta name=\"robots\" content=\"noindex, nofollow\" />";
            SeoReport report = new MetaChecker().Check(Document(head));

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "meta.robots.noindex", StringComparison.Ordinal));
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "meta.robots.nofollow", StringComparison.Ordinal));
        }

        [Fact]
        public void ParsesHeadAndDecodesEntities()
        {
            string head = "<title>A &amp; B page title that is long enough</title>"
                + "<meta name=\"description\" content=\"Fish &amp; chips, described at a length that clears the minimum threshold used here.\" />"
                + "<meta property=\"og:title\" content=\"A &amp; B\" />"
                + "<meta name=\"twitter:card\" content=\"summary_large_image\" />";
            MetaHead parsed = MetaHead.Parse(Document(head));

            Assert.Equal("A & B page title that is long enough", parsed.Title);
            Assert.StartsWith("Fish & chips", parsed.Description);
            Assert.Equal("A & B", parsed.OpenGraph("og:title"));
            Assert.Equal("summary_large_image", parsed.Twitter("card"));
            Assert.Equal("en", parsed.Lang);
        }

        [Fact]
        public void DuplicateTitlesAcrossPagesAreReported()
        {
            string head = "<title>The very same page title for every page</title>"
                + "<link rel=\"canonical\" href=\"https://example.com/a\" />";
            string other = head.Replace("https://example.com/a", "https://example.com/b", System.StringComparison.Ordinal);
            List<MetaPage> pages = new List<MetaPage>
            {
                new MetaPage("https://example.com/a", Document(head)),
                new MetaPage("https://example.com/b", Document(other))
            };

            SeoReport report = new MetaChecker().CheckPages(pages);
            int duplicates = 0;
            for (int i = 0; i < report.Findings.Count; i++)
            {
                if (string.Equals(report.Findings[i].Code, "meta.title.duplicate", StringComparison.Ordinal))
                {
                    duplicates++;
                }
            }

            Assert.Equal(2, duplicates);
        }

        [Fact]
        public void HreflangReciprocityIsCheckedAcrossPages()
        {
            string english = "<title>An English page title that is long enough</title>"
                + "<link rel=\"alternate\" hreflang=\"en\" href=\"https://example.com/en\" />"
                + "<link rel=\"alternate\" hreflang=\"fr\" href=\"https://example.com/fr\" />";
            string french = "<title>Une page francaise avec un titre assez long</title>"
                + "<link rel=\"alternate\" hreflang=\"fr\" href=\"https://example.com/fr\" />"
                + "<link rel=\"alternate\" hreflang=\"de\" href=\"https://example.com/de\" />";
            List<MetaPage> pages = new List<MetaPage>
            {
                new MetaPage("https://example.com/en", Document(english)),
                new MetaPage("https://example.com/fr", Document(french))
            };

            SeoReport report = new MetaChecker().CheckPages(pages);

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "meta.hreflang.not-reciprocal", StringComparison.Ordinal) && string.Equals(finding.Page, "https://example.com/en", StringComparison.Ordinal));
        }

        [Fact]
        public void CleanPagePasses()
        {
            string title = "A complete product page for testing";
            string description = "This page describes the product in enough detail for a search snippet to be useful.";
            string head = "<title>" + title + "</title>"
                + "<meta name=\"description\" content=\"" + description + "\" />"
                + "<link rel=\"canonical\" href=\"https://example.com/clean\" />"
                + "<link rel=\"alternate\" hreflang=\"en\" href=\"https://example.com/clean\" />"
                + "<meta property=\"og:title\" content=\"" + title + "\" />"
                + "<meta property=\"og:description\" content=\"" + description + "\" />"
                + "<meta property=\"og:image\" content=\"https://example.com/clean.png\" />"
                + "<meta name=\"twitter:card\" content=\"summary_large_image\" />";
            SeoReport report = new MetaChecker().Check(Document(head), "https://example.com/clean");

            Assert.True(report.Passed);
            Assert.Empty(report.Findings);
            Assert.Equal(100, report.Score);
        }

        [Fact]
        public void JsonReportCarriesCodesAndSeverity()
        {
            SeoReport report = new MetaChecker().Check(Document(string.Empty));
            string json = MetaChecker.ToJson(report);

            Assert.Contains("\"code\":\"meta.title.missing\"", json, System.StringComparison.Ordinal);
            Assert.Contains("\"severity\":\"error\"", json, System.StringComparison.Ordinal);
            Assert.Contains("\"passed\":false", json, System.StringComparison.Ordinal);
        }

        [Fact]
        public async Task CheckUrlReportsTheHttpStatusAndXRibotsTag()
        {
            using HttpClient client = new HttpClient(new UrlHandler(HttpStatusCode.NotFound, "noindex, nofollow", Document("")));

            SeoReport report = await MetaChecker.CheckUrlAsync("https://example.com/missing", client);

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "meta.http.status", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Error);
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "meta.xrobots.noindex", StringComparison.Ordinal));
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "meta.xrobots.nofollow", StringComparison.Ordinal));
        }

        [Fact]
        public void DuplicateDescriptionsAndShortsAreReported()
        {
            string shared = "A description shared by two pages that is long enough to be useful in a search result.";
            List<MetaPage> pages = new List<MetaPage>
            {
                new MetaPage("https://example.com/one", Document("<title>A page title that is long enough</title><meta name=\"description\" content=\"" + shared + "\" />")),
                new MetaPage("https://example.com/two", Document("<title>Another page title that is long enough</title><meta name=\"description\" content=\"" + shared + "\" />"))
            };

            SeoReport report = new MetaChecker().CheckPages(pages);
            SeoReport shortReport = new MetaChecker().Check(Document("<title>A page title that is long enough</title><meta name=\"description\" content=\"Too short.\" />"), "https://example.com/one");

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "meta.description.duplicate", StringComparison.Ordinal));
            Assert.Contains(shortReport.Findings, finding => string.Equals(finding.Code, "meta.description.short", StringComparison.Ordinal));
            Assert.Contains(shortReport.Findings, finding => string.Equals(finding.Code, "meta.twitter.missing", StringComparison.Ordinal));
        }

        [Fact]
        public void InvalidHreflangIsReported()
        {
            string head = "<title>A page title that is long enough</title>"
                + "<link rel=\"alternate\" hreflang=\"english\" href=\"https://example.com/en\" />";
            SeoReport report = new MetaChecker().Check(Document(head), "https://example.com/en");

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "meta.hreflang.invalid", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves the issue's page is caught: two description tags with different text are one warning-severity
        /// <c>meta.description.multiple</c> finding, not silence, and the cross-page <c>meta.description.duplicate</c>
        /// code is not used for a problem inside a single page.
        /// </summary>
        [Fact]
        public void ConflictingDescriptionsOnOnePageAreReported()
        {
            string head = "<title>A decent page title that is long enough ok</title>"
                + "<meta name=\"description\" content=\"First description of the page that is long enough to pass the minimum length check easily here.\" />"
                + "<meta name=\"description\" content=\"Second conflicting description of the page that is also long enough to pass the length check.\" />";
            SeoReport report = new MetaChecker().Check(Document(head), "https://example.com/");

            SeoFinding? finding = null;
            for (int i = 0; i < report.Findings.Count; i++)
            {
                if (string.Equals(report.Findings[i].Code, "meta.description.multiple", StringComparison.Ordinal))
                {
                    finding = report.Findings[i];
                }
            }

            Assert.NotNull(finding);
            Assert.Equal(SeoSeverity.Warning, finding!.Severity);
            Assert.DoesNotContain(report.Findings, item => string.Equals(item.Code, "meta.description.duplicate", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves every single-value tag is counted: a second <c>title</c>, <c>og:title</c>, <c>og:description</c>,
        /// <c>og:image</c> and <c>twitter:card</c> each produce their own code, so a page that declares two of each is
        /// reported for all of them.
        /// </summary>
        [Fact]
        public void DuplicateTitleOpenGraphAndTwitterTagsAreEachReported()
        {
            string head = "<title>First page title that is long enough</title>"
                + "<title>Second page title that is long enough</title>"
                + "<meta property=\"og:title\" content=\"First share title\" />"
                + "<meta property=\"og:title\" content=\"Second share title\" />"
                + "<meta property=\"og:description\" content=\"First share description.\" />"
                + "<meta property=\"og:description\" content=\"Second share description.\" />"
                + "<meta property=\"og:image\" content=\"https://example.com/one.png\" />"
                + "<meta property=\"og:image\" content=\"https://example.com/two.png\" />"
                + "<meta name=\"twitter:card\" content=\"summary\" />"
                + "<meta name=\"twitter:card\" content=\"summary_large_image\" />";
            SeoReport report = new MetaChecker().Check(Document(head), "https://example.com/");

            string[] codes =
            {
                "meta.title.multiple",
                "meta.og.title.multiple",
                "meta.og.description.multiple",
                "meta.og.image.multiple",
                "meta.twitter.card.multiple"
            };
            for (int i = 0; i < codes.Length; i++)
            {
                string code = codes[i];
                Assert.Contains(report.Findings, finding => string.Equals(finding.Code, code, StringComparison.Ordinal));
            }
        }

        /// <summary>
        /// Proves the check counts tags rather than comparing text: two identical <c>og:image</c> tags are still a
        /// warning, and the message says the content is the same so a caller knows the fix is only to remove the duplicate.
        /// </summary>
        [Fact]
        public void IdenticalDuplicateTagsAreStillReported()
        {
            string head = "<title>A page title that is long enough</title>"
                + "<meta property=\"og:image\" content=\"https://example.com/same.png\" />"
                + "<meta property=\"og:image\" content=\"https://example.com/same.png\" />";
            SeoReport report = new MetaChecker().Check(Document(head), "https://example.com/");

            SeoFinding? finding = null;
            for (int i = 0; i < report.Findings.Count; i++)
            {
                if (string.Equals(report.Findings[i].Code, "meta.og.image.multiple", StringComparison.Ordinal))
                {
                    finding = report.Findings[i];
                }
            }

            Assert.NotNull(finding);
            Assert.Contains("same content", finding!.Message, StringComparison.Ordinal);
            Assert.Equal(SeoSeverity.Warning, finding.Severity);
        }

        /// <summary>
        /// Proves a head with one of each tag raises no duplicate finding, so the new check does not add noise to a
        /// correct page.
        /// </summary>
        [Fact]
        public void SingleTagPageHasNoDuplicateFinding()
        {
            string head = "<title>A page title that is long enough</title>"
                + "<meta name=\"description\" content=\"A description long enough to pass the minimum length check in this test case.\" />"
                + "<meta property=\"og:title\" content=\"A share title\" />"
                + "<meta property=\"og:image\" content=\"https://example.com/one.png\" />"
                + "<meta name=\"twitter:card\" content=\"summary_large_image\" />";
            SeoReport report = new MetaChecker().Check(Document(head), "https://example.com/");

            Assert.DoesNotContain(report.Findings, finding => finding.Code.EndsWith(".multiple", StringComparison.Ordinal));
        }

        private sealed class UrlHandler : HttpMessageHandler
        {
            private readonly HttpStatusCode _status;
            private readonly string _xRobots;
            private readonly string _body;

            public UrlHandler(HttpStatusCode status, string xRobots, string body)
            {
                _status = status;
                _xRobots = xRobots;
                _body = body;
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                HttpResponseMessage response = new HttpResponseMessage(_status)
                {
                    Content = new StringContent(_body)
                };
                response.Headers.TryAddWithoutValidation("X-Robots-Tag", _xRobots);
                return Task.FromResult(response);
            }
        }
    }
}
