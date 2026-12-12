// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.A11yAudit;
using AnointedAutomation.A11yAudit.Crawl;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #851: the crawler collects the pages the site owner asked for, from a sitemap or an explicit list, through
    /// the shared guarded fetcher. Every test answers from a fake transport, so the tests run offline and prove the
    /// page cap, the same-host rule, the private-address guard, robots.txt, the byte cap, the concurrency bound and the
    /// determinism without a network.
    /// </summary>
    public class CrawlerTests
    {
        /// <summary>Proves a 60-URL sitemap with a page cap of 25 fetches exactly 25 pages and counts the other 35.</summary>
        [Fact]
        public async Task RunAsync_SixtyUrlSitemapMaxPages25_FetchesExactly25()
        {
            FakeSite site = new FakeSite();
            string[] urls = new string[60];
            for (int i = 0; i < urls.Length; i++)
            {
                urls[i] = "https://example.com/page-" + i;
                site.Add("/page-" + i, Page("page " + i));
            }
            site.Add("/sitemap.xml", Sitemap(urls), "application/xml");

            A11ySiteResult result = await A11yCrawler.RunAsync(SitemapOptions(site), CancellationToken.None);

            Assert.Equal(25, result.pagesAudited);
            Assert.Equal(25, site.PageRequestCount());
            Assert.Equal(35, result.pagesSkippedByCap);
        }

        /// <summary>Proves a sitemap entry on another host is never requested and is reported instead.</summary>
        [Fact]
        public async Task RunAsync_ForeignHostInSitemap_NeverRequested()
        {
            FakeSite site = new FakeSite();
            site.Add("/", Page("home"));
            site.Add("/sitemap.xml", Sitemap("https://example.com/", "https://other.example/away"), "application/xml");

            A11ySiteResult result = await A11yCrawler.RunAsync(SitemapOptions(site), CancellationToken.None);

            Assert.DoesNotContain(site.requested, entry => entry.StartsWith("other.example", StringComparison.Ordinal));
            Assert.Equal(1, result.pagesAudited);
            Assert.Contains(result.SiteFindings, finding => string.Equals(finding.RuleId, CrawlerFindingIds.ForeignHost, StringComparison.Ordinal));
        }

        /// <summary>Proves a private address in the list is never requested and counts as a page that could not be read.</summary>
        [Fact]
        public async Task RunAsync_PrivateAddressUrl_NeverRequested()
        {
            FakeSite site = new FakeSite();
            site.Add("/", Page("home"));

            A11ySiteResult result = await A11yCrawler.RunAsync(
                ListOptions(site, "https://example.com/", "http://10.0.0.5/"),
                CancellationToken.None);

            Assert.DoesNotContain(site.requested, entry => entry.StartsWith("10.0.0.5", StringComparison.Ordinal));
            Assert.Equal(1, result.pagesFailed);
            Assert.Contains(result.SiteFindings, finding => string.Equals(finding.RuleId, CrawlerFindingIds.PageFailed, StringComparison.Ordinal));
        }

        /// <summary>Proves a page that is not HTML is left out of the rules and reported with its own finding.</summary>
        [Fact]
        public async Task RunAsync_NonHtmlPage_SkippedWithFinding()
        {
            FakeSite site = new FakeSite();
            site.Add("/", Page("home"));
            site.Add("/guide.pdf", "%PDF-1.7", "application/pdf");

            A11ySiteResult result = await A11yCrawler.RunAsync(
                ListOptions(site, "https://example.com/", "https://example.com/guide.pdf"),
                CancellationToken.None);

            Assert.Equal(2, site.PageRequestCount());
            Assert.Contains(result.SiteFindings, finding => string.Equals(finding.RuleId, CrawlerFindingIds.PageNotHtml, StringComparison.Ordinal));
            Assert.Empty(result.Pages[1].Findings);
        }

        /// <summary>Proves a page that answers 404 is counted in pagesFailed and reported.</summary>
        [Fact]
        public async Task RunAsync_404Page_CountedFailed()
        {
            FakeSite site = new FakeSite();
            site.Add("/", Page("home"));

            A11ySiteResult result = await A11yCrawler.RunAsync(
                ListOptions(site, "https://example.com/", "https://example.com/gone"),
                CancellationToken.None);

            Assert.Equal(1, result.pagesFailed);
            Assert.Equal(404, result.Pages[1].statusCode);
        }

        /// <summary>Proves a path robots.txt disallows is not fetched and is counted instead.</summary>
        [Fact]
        public async Task RunAsync_RobotsDisallow_Honored()
        {
            FakeSite site = new FakeSite();
            site.Add("/robots.txt", "User-agent: *\nDisallow: /private\n", "text/plain");
            site.Add("/", Page("home"));
            site.Add("/private/a", Page("private"));

            A11ySiteResult result = await A11yCrawler.RunAsync(
                ListOptions(site, "https://example.com/", "https://example.com/private/a"),
                CancellationToken.None);

            Assert.DoesNotContain("/private/a", site.requested);
            Assert.Equal(1, result.pagesSkippedByRobots);
            Assert.Contains(result.SiteFindings, finding => string.Equals(finding.RuleId, CrawlerFindingIds.RobotsDisallowed, StringComparison.Ordinal));
        }

        /// <summary>Proves a robots.txt that answers 500 stops every page, as RFC 9309 says it must.</summary>
        [Fact]
        public async Task RunAsync_Robots500_AllPagesSkipped()
        {
            FakeSite site = new FakeSite();
            site.AddStatus("/robots.txt", 500);
            site.Add("/", Page("home"));

            A11ySiteResult result = await A11yCrawler.RunAsync(
                ListOptions(site, "https://example.com/"),
                CancellationToken.None);

            Assert.Equal(0, site.PageRequestCount());
            Assert.Equal(0, result.pagesAudited);
            Assert.Equal(1, result.pagesSkippedByRobots);
            Assert.Contains(result.SiteFindings, finding => string.Equals(finding.RuleId, CrawlerFindingIds.RobotsUnavailable, StringComparison.Ordinal));
        }

        /// <summary>Proves RespectRobots false reads a disallowed page and never asks for robots.txt.</summary>
        [Fact]
        public async Task RunAsync_RespectRobotsFalse_FetchesDisallowed()
        {
            FakeSite site = new FakeSite();
            site.Add("/robots.txt", "User-agent: *\nDisallow: /\n", "text/plain");
            site.Add("/private/a", Page("private"));

            A11yCrawlOptions options = ListOptions(site, "https://example.com/private/a");
            options.respectRobots = false;

            A11ySiteResult result = await A11yCrawler.RunAsync(options, CancellationToken.None);

            Assert.DoesNotContain(site.requested, entry => entry.EndsWith("/robots.txt", StringComparison.Ordinal));
            Assert.Equal(1, result.pagesAudited);
            Assert.Equal(0, result.pagesSkippedByRobots);
        }

        /// <summary>Proves a page over the byte cap is cut, flagged on the page and reported once on the site.</summary>
        [Fact]
        public async Task RunAsync_TruncatedPage_FindingAndContextFlag()
        {
            FakeSite site = new FakeSite();
            StringBuilder longPage = new StringBuilder("<html lang=\"en\"><head><title>long</title></head><body><main><h1>long</h1>");
            longPage.Append('x', 5000);
            longPage.Append("</main></body></html>");
            site.Add("/long", longPage.ToString());

            A11yCrawlOptions options = ListOptions(site, "https://example.com/long");
            options.maxPageBytes = 1000;

            A11ySiteResult result = await A11yCrawler.RunAsync(options, CancellationToken.None);

            Assert.True(result.Pages[0].truncated);
            Assert.Contains(result.SiteFindings, finding => string.Equals(finding.RuleId, CrawlerFindingIds.PageTruncated, StringComparison.Ordinal));
        }

        /// <summary>Proves two runs over one site give byte-identical JSON, so a stored run can be diffed against the next.</summary>
        [Fact]
        public async Task RunAsync_TwoRuns_ByteIdenticalJson()
        {
            FakeSite site = new FakeSite();
            site.Add("/", Page("home"));
            site.Add("/about", Page("about"));

            A11ySiteResult first = await A11yCrawler.RunAsync(
                ListOptions(site, "https://example.com/", "https://example.com/about"),
                CancellationToken.None);
            A11ySiteResult second = await A11yCrawler.RunAsync(
                ListOptions(site, "https://example.com/", "https://example.com/about"),
                CancellationToken.None);

            Assert.Equal(first.ToJson(), second.ToJson());
            Assert.Contains("\"pagesAudited\": 2", first.ToJson(), StringComparison.Ordinal);
        }

        /// <summary>Proves no more than the concurrency limit is in flight at once, so a crawl is polite to one server.</summary>
        [Fact]
        public async Task RunAsync_ConcurrencyBound_Respected()
        {
            FakeSite site = new FakeSite();
            site.delayAnswers = true;
            List<string> urls = new List<string>();
            for (int i = 0; i < 12; i++)
            {
                urls.Add("https://example.com/page-" + i);
                site.Add("/page-" + i, Page("page " + i));
            }

            A11yCrawlOptions options = ListOptions(site, urls.ToArray());
            options.concurrency = 3;

            A11ySiteResult result = await A11yCrawler.RunAsync(options, CancellationToken.None);

            Assert.Equal(12, result.pagesAudited);
            Assert.InRange(site.maxInFlight, 1, 3);
        }

        /// <summary>Proves a page cap of 0 is refused, instead of reading nothing or a whole site.</summary>
        [Fact]
        public void Validate_MaxPagesZero_Throws()
        {
            A11yCrawlOptions options = ValidOptions();
            options.maxPages = 0;

            Assert.Throws<ArgumentOutOfRangeException>(() => options.Validate());
        }

        /// <summary>Proves a page cap above the ceiling is refused, as the issue's 500 limit says.</summary>
        [Fact]
        public void Validate_MaxPages501_Throws()
        {
            A11yCrawlOptions options = ValidOptions();
            options.maxPages = 501;

            Assert.Throws<ArgumentOutOfRangeException>(() => options.Validate());
        }

        /// <summary>Proves a concurrency of 17 is refused, so a crawl cannot open more than 16 requests.</summary>
        [Fact]
        public void Validate_Concurrency17_Throws()
        {
            A11yCrawlOptions options = ValidOptions();
            options.concurrency = 17;

            Assert.Throws<ArgumentOutOfRangeException>(() => options.Validate());
        }

        /// <summary>Proves a sitemap crawl with no sitemap URL is refused, instead of guessing a path.</summary>
        [Fact]
        public void Validate_SitemapKindWithoutSitemapUrl_Throws()
        {
            A11yCrawlOptions options = ValidOptions();
            options.sourceKind = A11ySourceKind.Sitemap;

            Assert.Throws<ArgumentException>(() => options.Validate());
        }

        /// <summary>Proves a negative delay is refused, so politeness cannot be turned into a negative wait.</summary>
        [Fact]
        public void Validate_NegativeDelay_Throws()
        {
            A11yCrawlOptions options = ValidOptions();
            options.delayBetweenRequestsMs = -1;

            Assert.Throws<ArgumentOutOfRangeException>(() => options.Validate());
        }

        /// <summary>Builds options that pass validation, for the tests that change one value.</summary>
        /// <returns>The valid options.</returns>
        private static A11yCrawlOptions ValidOptions()
        {
            A11yCrawlOptions options = new A11yCrawlOptions();
            options.SiteUrl = "https://example.com/";
            options.sourceKind = A11ySourceKind.UrlList;
            options.Urls = new string[] { "https://example.com/" };
            return options;
        }

        /// <summary>Builds sitemap options over the fake site.</summary>
        /// <param name="site">The fake site.</param>
        /// <returns>The options.</returns>
        private static A11yCrawlOptions SitemapOptions(FakeSite site)
        {
            A11yCrawlOptions options = new A11yCrawlOptions();
            options.SiteUrl = "https://example.com/";
            options.sourceKind = A11ySourceKind.Sitemap;
            options.SitemapUrl = "https://example.com/sitemap.xml";
            options.Handler = site.Handler;
            options.timeoutSeconds = 2;
            return options;
        }

        /// <summary>Builds list options over the fake site.</summary>
        /// <param name="site">The fake site.</param>
        /// <param name="urls">The pages to read.</param>
        /// <returns>The options.</returns>
        private static A11yCrawlOptions ListOptions(FakeSite site, params string[] urls)
        {
            A11yCrawlOptions options = new A11yCrawlOptions();
            options.SiteUrl = "https://example.com/";
            options.sourceKind = A11ySourceKind.UrlList;
            options.Urls = urls;
            options.Handler = site.Handler;
            options.timeoutSeconds = 2;
            return options;
        }

        /// <summary>A page that passes every rule, with a title that names it.</summary>
        /// <param name="title">The page title.</param>
        /// <returns>The page HTML.</returns>
        private static string Page(string title)
        {
            return "<html lang=\"en\"><head><title>" + title + "</title></head><body><main><h1>" + title + "</h1></main></body></html>";
        }

        /// <summary>A sitemap that names the given URLs, in order.</summary>
        /// <param name="urls">The URLs.</param>
        /// <returns>The sitemap XML.</returns>
        private static string Sitemap(params string[] urls)
        {
            StringBuilder xml = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?><urlset>");
            for (int i = 0; i < urls.Length; i++)
            {
                xml.Append("<url><loc>").Append(urls[i]).Append("</loc></url>");
            }
            xml.Append("</urlset>");
            return xml.ToString();
        }

        /// <summary>
        /// The fake transport: it answers the paths a test registered, records every host and path it was asked for, and
        /// counts how many answers are open at once.
        /// </summary>
        private sealed class FakeSite
        {
            private readonly Dictionary<string, CrawlHttpResponse> _answers = new Dictionary<string, CrawlHttpResponse>(StringComparer.Ordinal);
            private int _inFlight;

            /// <summary>Every host and path the crawler asked for, in order.</summary>
            internal List<string> requested { get; } = new List<string>();

            /// <summary>The largest number of answers open at the same time.</summary>
            internal int maxInFlight { get; private set; }

            /// <summary>True to keep each answer open for a moment, so a concurrency test can see the overlap.</summary>
            internal bool delayAnswers { get; set; }

            /// <summary>Registers a 200 answer for a path.</summary>
            /// <param name="path">The absolute path.</param>
            /// <param name="body">The body.</param>
            /// <param name="contentType">The content type.</param>
            internal void Add(string path, string body, string contentType = "text/html; charset=utf-8")
            {
                _answers[path] = new CrawlHttpResponse(200, contentType, Encoding.UTF8.GetBytes(body), null);
            }

            /// <summary>Registers an answer with a status other than 200 for a path.</summary>
            /// <param name="path">The absolute path.</param>
            /// <param name="statusCode">The status.</param>
            internal void AddStatus(string path, int statusCode)
            {
                _answers[path] = new CrawlHttpResponse(statusCode, "text/plain", Array.Empty<byte>(), null);
            }

            /// <summary>Counts the requests that are pages, not robots.txt or the sitemap.</summary>
            /// <returns>The number of page requests.</returns>
            internal int PageRequestCount()
            {
                int count = 0;
                for (int i = 0; i < requested.Count; i++)
                {
                    if (!requested[i].EndsWith("/robots.txt", StringComparison.Ordinal)
                        && !requested[i].EndsWith("/sitemap.xml", StringComparison.Ordinal))
                    {
                        count++;
                    }
                }

                return count;
            }

            /// <summary>Answers one read.</summary>
            /// <param name="uri">The URL asked for.</param>
            /// <param name="cancellationToken">Cancels the read.</param>
            /// <returns>The answer.</returns>
            internal async Task<CrawlHttpResponse> Handler(Uri uri, CancellationToken cancellationToken)
            {
                requested.Add(uri.Host + uri.AbsolutePath);
                int open = Interlocked.Increment(ref _inFlight);
                if (open > maxInFlight)
                {
                    maxInFlight = open;
                }

                try
                {
                    if (delayAnswers)
                    {
                        await Task.Delay(5, cancellationToken);
                    }

                    CrawlHttpResponse answer;
                    if (_answers.TryGetValue(uri.AbsolutePath, out answer!))
                    {
                        return answer;
                    }

                    return new CrawlHttpResponse(404, "text/plain", Array.Empty<byte>(), null);
                }
                finally
                {
                    Interlocked.Decrement(ref _inFlight);
                }
            }
        }
    }
}
