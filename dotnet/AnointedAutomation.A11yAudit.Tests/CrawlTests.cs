// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.A11yAudit;
using AnointedAutomation.A11yAudit.Crawl;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #850 and #851: the guarded fetcher and the crawler. Every test answers from a fake transport, so the tests
    /// run offline and prove the safeguards, the determinism and the skip counts without a network.
    /// </summary>
    public class CrawlTests
    {

        /// <summary>Proves a full audit runs the rules on each page, merges nothing it was not given and reports the site rule.</summary>
        [Fact]
        public async Task Auditor_RunsTheRulesAndTheSiteRules()
        {
            FakeSite site = new FakeSite();
            site.Add("/", "<html lang=\"en\"><head><title>home</title></head><body><main><a href=\"/help\">Help</a><a href=\"#top\"><img src=\"x.png\"></a></main></body></html>");
            site.Add("/help", Page("help"));

            A11ySiteResult result = await A11ySiteAuditor.RunAsync(
                "https://example.com/",
                new CrawlOptions(),
                Fetcher(site),
                null,
                CancellationToken.None);

            Assert.Equal(2, result.pagesAudited);
            Assert.Equal(0, result.pagesFailed);
            Assert.Contains(result.Pages[0].Findings, finding => string.Equals(finding.RuleId, "link-name", StringComparison.Ordinal));
            Assert.Contains(result.SiteFindings, finding => string.Equals(finding.RuleId, "consistent-help", StringComparison.Ordinal));
        }

        /// <summary>Proves the default politeness delay is 250 ms, the floor #860 asks for, so a caller who says nothing still waits.</summary>
        [Fact]
        public void CrawlOptions_DefaultDelay_Is250()
        {
            Assert.Equal(250, CrawlOptions.DefaultDelayMs);
            Assert.Equal(250, new CrawlOptions().delayMs);
        }

        /// <summary>Proves a page cap above the ceiling is refused, so a mistake cannot read a whole site.</summary>
        [Fact]
        public void CrawlOptions_RefuseAPageCapAboveTheCeiling()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CrawlOptions(CrawlOptions.MaxPageCeiling + 1));
        }

        /// <summary>Proves a page robots.txt disallows is not fetched and is counted instead.</summary>
        [Fact]
        public async Task Crawl_ObeysRobotsDisallow()
        {
            FakeSite site = new FakeSite();
            site.Add("/", Links("/private", "/public"));
            site.Add("/robots.txt", "User-agent: *\nDisallow: /private\n", "text/plain");
            site.Add("/public", Page("public"));

            CrawlOutcome outcome = await Crawler(site).CrawlAsync("https://example.com/", new CrawlOptions(), CancellationToken.None);

            Assert.Equal(new[] { "/", "/public" }, outcome.Pages.Select(p => new Uri(p.Url).AbsolutePath));
            Assert.Equal(1, outcome.pagesSkippedByRobots);
        }

        /// <summary>Proves the crawl reads same-host pages once, in document order, and never leaves the host.</summary>
        [Fact]
        public async Task Crawl_ReadsSameHostPagesOnceInDocumentOrder()
        {
            FakeSite site = new FakeSite();
            site.Add("/", Links("/b", "/c", "https://other.example/x"));
            site.Add("/b", Page("b"));
            site.Add("/c", Page("c"));

            CrawlOutcome outcome = await Crawler(site).CrawlAsync("https://example.com/", new CrawlOptions(), CancellationToken.None);

            Assert.Equal(new[] { "/", "/b", "/c" }, outcome.Pages.Select(p => new Uri(p.Url).AbsolutePath));
        }

        /// <summary>Proves the pages a same-host sitemap names are audited, so a site with no links between pages is covered.</summary>
        [Fact]
        public async Task Crawl_ReadsSitemapPages()
        {
            FakeSite site = new FakeSite();
            site.Add("/", Page("home"));
            site.Add("/sitemap.xml", Sitemap("https://example.com/only"), "application/xml");
            site.Add("/only", Page("only"));

            CrawlOutcome outcome = await Crawler(site).CrawlAsync("https://example.com/", new CrawlOptions(), CancellationToken.None);

            Assert.Equal(new[] { "/", "/only" }, outcome.Pages.Select(p => new Uri(p.Url).AbsolutePath));
        }

        /// <summary>Proves the page cap stops the crawl and its count says how many pages it left out.</summary>
        [Fact]
        public async Task Crawl_StopsAtThePageCap()
        {
            FakeSite site = new FakeSite();
            site.Add("/", Links("/b", "/c", "/d"));
            site.Add("/b", Page("b"));
            site.Add("/c", Page("c"));
            site.Add("/d", Page("d"));

            CrawlOutcome outcome = await Crawler(site).CrawlAsync("https://example.com/", new CrawlOptions(2), CancellationToken.None);

            Assert.Equal(2, outcome.Pages.Count);
            Assert.Equal(2, outcome.pagesSkippedByCap);
        }

        /// <summary>Proves the crawl waits the delay between two page reads and does not wait before the first one.</summary>
        [Fact]
        public async Task Crawl_WaitsBetweenPages_NotBeforeFirst()
        {
            FakeSite twoPages = new FakeSite();
            twoPages.Add("/", Links("/b"));
            twoPages.Add("/b", Page("b"));
            Stopwatch paced = Stopwatch.StartNew();
            await Crawler(twoPages).CrawlAsync("https://example.com/", new CrawlOptions(2, delayMs: 250), CancellationToken.None);
            paced.Stop();

            FakeSite onePage = new FakeSite();
            onePage.Add("/", Page("home"));
            Stopwatch first = Stopwatch.StartNew();
            await Crawler(onePage).CrawlAsync(
                "https://example.com/",
                new CrawlOptions(1, respectRobots: false, useSitemap: false, delayMs: 10000),
                CancellationToken.None);
            first.Stop();

            Assert.True(
                paced.ElapsedMilliseconds >= 250,
                "The crawl did not wait 250 ms between two page reads: " + paced.ElapsedMilliseconds + " ms.");
            Assert.True(
                first.ElapsedMilliseconds < 1000,
                "The crawl waited before the first page read: " + first.ElapsedMilliseconds + " ms.");
        }

        /// <summary>Proves a body over the byte cap is cut and marked truncated, so a report says it read part of a page.</summary>
        [Fact]
        public async Task Fetch_CapsTheBody()
        {
            FakeSite site = new FakeSite();
            site.Add("/", new string('a', 200), "text/html");

            GuardedFetchResult result = await Fetcher(site, maxBytes: 50).FetchAsync("https://example.com/", CancellationToken.None);

            Assert.True(result.truncated);
            Assert.Equal(50, result.bytesRead);
            Assert.Equal(50, result.Body.Length);
        }

        /// <summary>Proves one same-host redirect is followed and the final URL is reported.</summary>
        [Fact]
        public async Task Fetch_FollowsOneSameHostRedirect()
        {
            FakeSite site = new FakeSite();
            site.AddRedirect("/old", "/new");
            site.Add("/new", "<html lang=\"en\"><head><title>n</title></head><body><main>x</main></body></html>");

            GuardedFetchResult result = await Fetcher(site).FetchAsync("https://example.com/old", CancellationToken.None);

            Assert.Null(result.Failure);
            Assert.Equal("https://example.com/new", result.FinalUrl);
            Assert.True(result.IsHtml());
        }

        /// <summary>Proves the fetcher refuses a loopback target without calling the transport, so the guard is in front of the read.</summary>
        [Fact]
        public async Task Fetch_RefusesLoopback()
        {
            FakeSite site = new FakeSite();

            GuardedFetchResult result = await Fetcher(site).FetchAsync("http://127.0.0.1/", CancellationToken.None);

            Assert.NotNull(result.Failure);
            Assert.Empty(site.requested);
        }

        /// <summary>Proves a transport that returns no answer on the redirect hop yields a failure, not a null result.</summary>
        [Fact]
        public async Task Fetch_ReportsNoAnswerFromRedirectTarget()
        {
            int reads = 0;
            GuardedFetcher fetcher = new GuardedFetcher(
                (uri, cancellationToken) =>
                {
                    reads++;
                    return reads == 1
                        ? Task.FromResult(new CrawlHttpResponse(301, "text/html", Array.Empty<byte>(), "/new"))
                        : Task.FromResult<CrawlHttpResponse>(null!);
                },
                TimeSpan.FromSeconds(2),
                GuardedFetcher.DefaultMaxBytes);

            GuardedFetchResult result = await fetcher.FetchAsync("https://example.com/old", CancellationToken.None);

            Assert.NotNull(result.Failure);
            Assert.Contains("no answer", result.Failure);
        }

        /// <summary>Proves a redirect to another host is refused, so a site cannot send the audit somewhere else.</summary>
        [Fact]
        public async Task Fetch_StopsOnCrossHostRedirect()
        {
            FakeSite site = new FakeSite();
            site.AddRedirect("/old", "https://other.example/new");

            GuardedFetchResult result = await Fetcher(site).FetchAsync("https://example.com/old", CancellationToken.None);

            Assert.NotNull(result.Failure);
            Assert.Contains("other.example", result.Failure);
        }

        /// <summary>Proves two spellings of one page normalize to one URL, so the crawl fetches it once.</summary>
        [Fact]
        public void Normalize_DropsTheFragmentAndDefaultPort()
        {
            Assert.Equal("https://example.com/a?b=1", UrlGuard.Normalize("HTTPS://Example.com:443/a?b=1#top"));
        }

        /// <summary>Proves a public host and a public address are allowed, so the guard does not block the audits it exists for.</summary>
        [Theory]
        [InlineData("example.com")]
        [InlineData("www.anointedautomation.net")]
        [InlineData("8.8.8.8")]
        public void UrlGuard_AllowsPublicHosts(string host)
        {
            Assert.False(UrlGuard.IsBlockedAddress(host));
        }
        /// <summary>Proves the host guard refuses loopback and private addresses, so a crawl cannot reach a server behind the firewall.</summary>
        [Theory]
        [InlineData("localhost")]
        [InlineData("api.localhost")]
        [InlineData("127.0.0.1")]
        [InlineData("10.1.2.3")]
        [InlineData("172.16.0.9")]
        [InlineData("192.168.1.4")]
        [InlineData("169.254.1.1")]
        [InlineData("0.0.0.0")]
        [InlineData("::1")]
        [InlineData("fd00::1")]
        public void UrlGuard_BlocksInternalAddresses(string host)
        {
            Assert.True(UrlGuard.IsBlockedAddress(host));
        }

        /// <summary>Builds a crawler over the fake site.</summary>
        /// <param name="site">The fake site.</param>
        /// <returns>The crawler.</returns>
        private static SiteCrawler Crawler(FakeSite site)
        {
            return new SiteCrawler(Fetcher(site));
        }

        /// <summary>Builds a fetcher over the fake site, with a small byte cap when a test needs one.</summary>
        /// <param name="site">The fake site.</param>
        /// <param name="maxBytes">The byte cap, or 0 for the default.</param>
        /// <returns>The fetcher.</returns>
        private static GuardedFetcher Fetcher(FakeSite site, int maxBytes = 0)
        {
            return new GuardedFetcher(
                site.Handler,
                TimeSpan.FromSeconds(2),
                maxBytes == 0 ? GuardedFetcher.DefaultMaxBytes : maxBytes);
        }

        /// <summary>A page whose main content holds one link per target.</summary>
        /// <param name="targets">The href values.</param>
        /// <returns>The page HTML.</returns>
        private static string Links(params string[] targets)
        {
            StringBuilder body = new StringBuilder("<html lang=\"en\"><head><title>home</title></head><body><main>");
            for (int i = 0; i < targets.Length; i++)
            {
                body.Append("<a href=\"").Append(targets[i]).Append("\">Link ").Append(i + 1).Append("</a>");
            }
            body.Append("</main></body></html>");
            return body.ToString();
        }

        /// <summary>A page that passes every rule, with a title that names it.</summary>
        /// <param name="title">The page title.</param>
        /// <returns>The page HTML.</returns>
        private static string Page(string title)
        {
            return "<html lang=\"en\"><head><title>" + title + "</title></head><body><main><h1>" + title + "</h1></main></body></html>";
        }

        /// <summary>A sitemap that names the given URLs.</summary>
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

        /// <summary>The fake transport: it answers the paths a test registered and records every read.</summary>
        private sealed class FakeSite
        {
            private readonly Dictionary<string, CrawlHttpResponse> _answers = new Dictionary<string, CrawlHttpResponse>(StringComparer.Ordinal);

            /// <summary>Every path the crawler asked for, in order.</summary>
            internal List<string> requested { get; } = new List<string>();

            /// <summary>Registers an answer for a path.</summary>
            /// <param name="path">The absolute path.</param>
            /// <param name="body">The body.</param>
            /// <param name="contentType">The content type.</param>
            internal void Add(string path, string body, string contentType = "text/html; charset=utf-8")
            {
                _answers[path] = new CrawlHttpResponse(200, contentType, Encoding.UTF8.GetBytes(body), null);
            }

            /// <summary>Registers a redirect from one path to another.</summary>
            /// <param name="path">The path that redirects.</param>
            /// <param name="location">The redirect target.</param>
            internal void AddRedirect(string path, string location)
            {
                _answers[path] = new CrawlHttpResponse(301, "text/html", Array.Empty<byte>(), location);
            }

            /// <summary>Answers one read.</summary>
            /// <param name="uri">The URL asked for.</param>
            /// <param name="cancellationToken">Cancels the read.</param>
            /// <returns>The answer.</returns>
            internal Task<CrawlHttpResponse> Handler(Uri uri, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                requested.Add(uri.AbsolutePath);
                CrawlHttpResponse answer;
                if (_answers.TryGetValue(uri.AbsolutePath, out answer!))
                {
                    return Task.FromResult(answer);
                }

                return Task.FromResult(new CrawlHttpResponse(404, "text/plain", Array.Empty<byte>(), null));
            }
        }
    }
}
