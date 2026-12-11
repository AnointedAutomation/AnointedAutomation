// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.SEO.Audit;
using Xunit;

namespace AnointedAutomation.SEO.Tests
{
    /// <summary>
    /// Proves the live audit checks link integrity: every sitemap URL answers 200 without a redirect, every canonical
    /// target answers 200 without a redirect, and a redirect and canonical that point at each other is a loop.
    /// </summary>
    public sealed class LinkIntegrityTests
    {
        private const string Origin = "https://example.com";

        /// <summary>A sitemap of three URLs that all answer 200 with self canonicals reports no link finding.</summary>
        [Fact]
        public async Task CleanSitemap_NoNewFindings()
        {
            FakeHandler handler = Site("https://example.com/a", "https://example.com/b", "https://example.com/c")
                .Add("https://example.com/a", Page("https://example.com/a"))
                .Add("https://example.com/b", Page("https://example.com/b"))
                .Add("https://example.com/c", Page("https://example.com/c"));

            SeoAuditResult result = await SeoAudit.CheckAsync(Origin + "/", Options(handler));

            Assert.DoesNotContain(result.Report.Findings, finding => IsLinkFinding(finding.Code));
        }

        /// <summary>
        /// Proves the /services case the trial missed: a sitemap URL that redirects to its trailing-slash form whose
        /// canonical points back reports one redirect and one redirect-canonical loop.
        /// </summary>
        [Fact]
        public async Task TrailingSlashRedirectWithCanonicalBack_ReportsRedirectAndLoop()
        {
            FakeHandler handler = Site("https://example.com/services")
                .AddRedirect("https://example.com/services", "https://example.com/services/", 301)
                .Add("https://example.com/services/", Page("https://example.com/services"));

            SeoAuditResult result = await SeoAudit.CheckAsync(Origin + "/", Options(handler));

            Assert.Single(result.Report.Findings, finding => string.Equals(finding.Code, "audit.sitemap-url.redirect", StringComparison.Ordinal));
            Assert.Single(result.Report.Findings, finding => string.Equals(finding.Code, "audit.redirect-canonical-loop", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Report.Findings, finding => string.Equals(finding.Code, "audit.canonical.redirect", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Report.Findings, finding => string.Equals(finding.Code, "audit.sitemap-url.status", StringComparison.Ordinal));
        }

        /// <summary>Proves a sitemap URL that answers 404 is an audit.sitemap-url.status Error naming the status.</summary>
        [Fact]
        public async Task NotFound_ReportsStatus()
        {
            FakeHandler handler = Site("https://example.com/gone");

            SeoAuditResult result = await SeoAudit.CheckAsync(Origin + "/", Options(handler));

            SeoFinding finding = Assert.Single(result.Report.Findings, entry => string.Equals(entry.Code, "audit.sitemap-url.status", StringComparison.Ordinal));
            Assert.Equal(SeoSeverity.Error, finding.Severity);
            Assert.Contains("404", finding.Message, StringComparison.Ordinal);
            Assert.Contains("https://example.com/gone", finding.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves a sitemap URL whose request times out is an audit.sitemap-url.unreachable Error with the reason.</summary>
        [Fact]
        public async Task Timeout_ReportsUnreachable()
        {
            FakeHandler handler = Site("https://example.com/slow")
                .AddThrowing("https://example.com/slow", new TaskCanceledException("the request took too long"));

            SeoAuditResult result = await SeoAudit.CheckAsync(Origin + "/", Options(handler));

            SeoFinding finding = Assert.Single(result.Report.Findings, entry => string.Equals(entry.Code, "audit.sitemap-url.unreachable", StringComparison.Ordinal));
            Assert.Equal(SeoSeverity.Error, finding.Severity);
            Assert.Contains("timed out", finding.Message, StringComparison.Ordinal);
            Assert.Contains("the request took too long", finding.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves a &lt;loc&gt; on another host is a Warning and is never requested, so a sitemap cannot make the audit
        /// fetch a third-party site.
        /// </summary>
        [Fact]
        public async Task ForeignHostLoc_ReportsForeignHostAndMakesNoRequest()
        {
            FakeHandler handler = Site("https://other.example/page", "https://example.com/a")
                .Add("https://example.com/a", Page("https://example.com/a"));

            SeoAuditResult result = await SeoAudit.CheckAsync(Origin + "/", Options(handler));

            SeoFinding finding = Assert.Single(result.Report.Findings, entry => string.Equals(entry.Code, "audit.sitemap-url.foreign-host", StringComparison.Ordinal));
            Assert.Equal(SeoSeverity.Warning, finding.Severity);
            Assert.DoesNotContain(handler.Requests, request => request.Contains("other.example", StringComparison.Ordinal));
        }

        /// <summary>Proves a canonical target that answers 301 is an audit.canonical.redirect Warning.</summary>
        [Fact]
        public async Task CanonicalRedirects_ReportsCanonicalRedirect()
        {
            FakeHandler handler = Site("https://example.com/a")
                .Add("https://example.com/a", Page("https://example.com/target"))
                .AddRedirect("https://example.com/target", "https://example.com/final", 301);

            SeoAuditResult result = await SeoAudit.CheckAsync(Origin + "/", Options(handler));

            SeoFinding finding = Assert.Single(result.Report.Findings, entry => string.Equals(entry.Code, "audit.canonical.redirect", StringComparison.Ordinal));
            Assert.Equal(SeoSeverity.Warning, finding.Severity);
            Assert.Contains("https://example.com/target", finding.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves a canonical target that answers 404 is an audit.canonical.status Error.</summary>
        [Fact]
        public async Task CanonicalNotFound_ReportsCanonicalStatus()
        {
            FakeHandler handler = Site("https://example.com/a")
                .Add("https://example.com/a", Page("https://example.com/missing"));

            SeoAuditResult result = await SeoAudit.CheckAsync(Origin + "/", Options(handler));

            SeoFinding finding = Assert.Single(result.Report.Findings, entry => string.Equals(entry.Code, "audit.canonical.status", StringComparison.Ordinal));
            Assert.Equal(SeoSeverity.Error, finding.Severity);
            Assert.Contains("https://example.com/missing", finding.Message, StringComparison.Ordinal);
            Assert.Contains("404", finding.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves two pages that canonicalize to each other report one audit.canonical.loop, not one per page.</summary>
        [Fact]
        public async Task MutualCanonicals_ReportsCanonicalLoop()
        {
            FakeHandler handler = Site("https://example.com/a", "https://example.com/b")
                .Add("https://example.com/a", Page("https://example.com/b"))
                .Add("https://example.com/b", Page("https://example.com/a"));

            SeoAuditResult result = await SeoAudit.CheckAsync(Origin + "/", Options(handler));

            SeoFinding finding = Assert.Single(result.Report.Findings, entry => string.Equals(entry.Code, "audit.canonical.loop", StringComparison.Ordinal));
            Assert.Equal(SeoSeverity.Error, finding.Severity);
            Assert.Contains("https://example.com/a", finding.Message, StringComparison.Ordinal);
            Assert.Contains("https://example.com/b", finding.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves the MaxUrls cap is honest: 120 sitemap URLs with MaxUrls 50 request exactly 50 of them and add one
        /// audit.links.capped Info naming how many were checked and skipped.
        /// </summary>
        [Fact]
        public async Task Cap50Of120_Requests50SitemapUrlsAndAddsCapped()
        {
            string[] urls = new string[120];
            FakeHandler handler = new FakeHandler()
                .Add(Origin + "/", Page(Origin + "/"))
                .Add(Origin + "/robots.txt", "User-agent: *\nAllow: /\n", "text/plain")
                .Add(Origin + "/llms.txt", "# Example\n", "text/plain")
                .Add(Origin + "/llms.json", "{\"title\":\"Example\"}", "application/json")
                .Add(Origin + "/openai.json", "{\"products\":[]}", "application/json");
            for (int i = 0; i < urls.Length; i++)
            {
                urls[i] = Origin + "/page-" + i;
                handler.Add(urls[i], Page(urls[i]));
            }
            handler.Add(Origin + "/sitemap.xml", Sitemap(urls), "application/xml");

            SeoAuditResult result = await SeoAudit.CheckAsync(Origin + "/", Options(handler));

            int requested = 0;
            for (int i = 0; i < urls.Length; i++)
            {
                requested += handler.RequestsTo(urls[i]);
            }
            Assert.Equal(50, requested);
            SeoFinding capped = Assert.Single(result.Report.Findings, finding => string.Equals(finding.Code, "audit.links.capped", StringComparison.Ordinal));
            Assert.Equal(SeoSeverity.Info, capped.Severity);
            Assert.Contains("Checked 50 of 120 sitemap URLs", capped.Message, StringComparison.Ordinal);
            Assert.Contains("70 were skipped", capped.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves MaxUrls 0 turns the step off: no sitemap URL is requested and no cap finding is added.</summary>
        [Fact]
        public async Task MaxUrlsZero_MakesNoExtraRequest()
        {
            FakeHandler handler = Site("https://example.com/a")
                .Add("https://example.com/a", Page("https://example.com/a"));

            SeoAuditResult result = await SeoAudit.CheckAsync(Origin + "/", Options(handler, options => options.MaxUrls = 0));

            Assert.Equal(0, handler.RequestsTo("https://example.com/a"));
            Assert.DoesNotContain(result.Report.Findings, finding => IsLinkFinding(finding.Code));
        }

        /// <summary>Proves the worker pool never has more than the configured concurrency of requests in flight.</summary>
        [Fact]
        public async Task ConcurrencyNeverExceedsSetting()
        {
            FakeHandler handler = new FakeHandler()
                .Add(Origin + "/", Page(Origin + "/"))
                .Add(Origin + "/robots.txt", "User-agent: *\nAllow: /\n", "text/plain")
                .Add(Origin + "/llms.txt", "# Example\n", "text/plain")
                .Add(Origin + "/llms.json", "{\"title\":\"Example\"}", "application/json")
                .Add(Origin + "/openai.json", "{\"products\":[]}", "application/json");
            string[] urls = new string[6];
            for (int i = 0; i < urls.Length; i++)
            {
                urls[i] = Origin + "/slow-" + i;
                handler.AddDelayed(urls[i], Page(urls[i]), 40);
            }
            handler.Add(Origin + "/sitemap.xml", Sitemap(urls), "application/xml");

            await SeoAudit.CheckAsync(Origin + "/", Options(handler, options => options.Concurrency = 4));

            Assert.True(handler.MaxInFlight <= 4, "max in flight was " + handler.MaxInFlight);
            Assert.True(handler.MaxInFlight > 1, "the links were checked one at a time, so concurrency was not exercised");
        }

        /// <summary>Proves findings are added in sitemap order even when a later URL answers first.</summary>
        [Fact]
        public async Task OutputOrderEqualsSitemapOrder()
        {
            FakeHandler handler = new FakeHandler()
                .Add(Origin + "/", Page(Origin + "/"))
                .Add(Origin + "/robots.txt", "User-agent: *\nAllow: /\n", "text/plain")
                .Add(Origin + "/llms.txt", "# Example\n", "text/plain")
                .Add(Origin + "/llms.json", "{\"title\":\"Example\"}", "application/json")
                .Add(Origin + "/openai.json", "{\"products\":[]}", "application/json")
                .AddDelayedStatus(Origin + "/first", 404, 60)
                .AddDelayedStatus(Origin + "/second", 404, 30)
                .Add(Origin + "/sitemap.xml", Sitemap(Origin + "/first", Origin + "/second", Origin + "/third"), "application/xml");

            SeoAuditResult result = await SeoAudit.CheckAsync(Origin + "/", Options(handler));

            List<string?> pages = new List<string?>();
            for (int i = 0; i < result.Report.Findings.Count; i++)
            {
                SeoFinding finding = result.Report.Findings[i];
                if (string.Equals(finding.Code, "audit.sitemap-url.status", StringComparison.Ordinal))
                {
                    pages.Add(finding.Page);
                }
            }
            Assert.Equal(new[] { Origin + "/first", Origin + "/second", Origin + "/third" }, pages);
        }

        /// <summary>
        /// Proves a &lt;loc&gt; on a loopback address is refused with the existing blocked finding and never requested.
        /// </summary>
        [Fact]
        public async Task PrivateLoc_NotRequestedAndReportedBlocked()
        {
            FakeHandler handler = Site("http://127.0.0.1/admin");

            SeoAuditResult result = await SeoAudit.CheckAsync(Origin + "/", Options(handler));

            Assert.DoesNotContain(handler.Requests, request => request.Contains("127.0.0.1", StringComparison.Ordinal));
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "audit.fetch.blocked", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Report.Findings, finding => string.Equals(finding.Code, "audit.sitemap-url.unreachable", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves the page cap applies to a sitemap URL: a 5 MB body is read only up to MaxPageBytes, so a canonical
        /// past the cap is never seen and its target is never requested.
        /// </summary>
        [Fact]
        public async Task OversizeBody_ReadOnlyToMaxPageBytes()
        {
            string body = "<html><head>" + new string('x', 5_000_000)
                + "<link rel=\"canonical\" href=\"https://example.com/deep\"></head></html>";
            FakeHandler handler = Site("https://example.com/big")
                .Add("https://example.com/big", body, "text/html");

            SeoAuditResult result = await SeoAudit.CheckAsync(Origin + "/", Options(handler, options => options.MaxPageBytes = 1000));

            Assert.Equal(0, handler.RequestsTo("https://example.com/deep"));
            Assert.DoesNotContain(result.Report.Findings, finding => string.Equals(finding.Code, "audit.canonical.status", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Report.Findings, finding => string.Equals(finding.Code, "audit.canonical.redirect", StringComparison.Ordinal));
        }

        /// <summary>Proves a negative MaxUrls is refused before any request instead of being clamped.</summary>
        [Fact]
        public async Task NegativeMaxUrls_Throws()
        {
            FakeHandler handler = Site("https://example.com/a");

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
                () => SeoAudit.CheckAsync(Origin + "/", Options(handler, options => options.MaxUrls = -1)));
            Assert.Empty(handler.Requests);
        }

        /// <summary>Proves a concurrency outside 1 to 16 is refused before any request instead of being clamped.</summary>
        [Theory]
        [InlineData(0)]
        [InlineData(17)]
        public async Task ConcurrencyOutOfRange_Throws(int concurrency)
        {
            FakeHandler handler = Site("https://example.com/a");

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
                () => SeoAudit.CheckAsync(Origin + "/", Options(handler, options => options.Concurrency = concurrency)));
            Assert.Empty(handler.Requests);
        }

        /// <summary>Proves a child sitemap that is not well-formed XML is reported as sitemap.invalid naming the child.</summary>
        [Fact]
        public async Task MalformedChildSitemap_ReportsSitemapInvalid()
        {
            string child = Origin + "/sitemap-pages.xml";
            FakeHandler handler = SiteIndex(child)
                .Add(child, "<urlset><url><loc>" + Origin + "/a</loc>", "application/xml");

            SeoAuditResult result = await SeoAudit.CheckAsync(Origin + "/", Options(handler));

            SeoFinding finding = Assert.Single(result.Report.Findings, entry => string.Equals(entry.Code, "sitemap.invalid", StringComparison.Ordinal));
            Assert.Equal(SeoSeverity.Error, finding.Severity);
            Assert.Equal(child, finding.Page);
            Assert.Contains("not valid XML", finding.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves a child sitemap that answers 404 is reported as sitemap.unreadable instead of being skipped.</summary>
        [Fact]
        public async Task NotFoundChildSitemap_ReportsUnreadable()
        {
            string child = Origin + "/sitemap-pages.xml";
            FakeHandler handler = SiteIndex(child);

            SeoAuditResult result = await SeoAudit.CheckAsync(Origin + "/", Options(handler));

            SeoFinding finding = Assert.Single(result.Report.Findings, entry => string.Equals(entry.Code, "sitemap.unreadable", StringComparison.Ordinal));
            Assert.Equal(SeoSeverity.Error, finding.Severity);
            Assert.Equal(child, finding.Page);
            Assert.Contains("it answered 404", finding.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves a child sitemap whose request fails is reported as sitemap.unreadable with the reason.</summary>
        [Fact]
        public async Task FailedChildSitemap_ReportsUnreadable()
        {
            string child = Origin + "/sitemap-pages.xml";
            FakeHandler handler = SiteIndex(child)
                .AddThrowing(child, new HttpRequestException("connection refused"));

            SeoAuditResult result = await SeoAudit.CheckAsync(Origin + "/", Options(handler));

            SeoFinding finding = Assert.Single(result.Report.Findings, entry => string.Equals(entry.Code, "sitemap.unreadable", StringComparison.Ordinal));
            Assert.Equal(child, finding.Page);
            Assert.Contains("connection refused", finding.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves a child sitemap on a private address is reported as blocked and is never requested.</summary>
        [Fact]
        public async Task BlockedChildSitemap_ReportsBlocked()
        {
            string child = "http://127.0.0.1/sitemap-pages.xml";
            FakeHandler handler = SiteIndex(child);

            SeoAuditResult result = await SeoAudit.CheckAsync(Origin + "/", Options(handler));

            Assert.DoesNotContain(handler.Requests, request => request.Contains("127.0.0.1", StringComparison.Ordinal));
            SeoFinding finding = Assert.Single(result.Report.Findings, entry => string.Equals(entry.Code, "audit.fetch.blocked", StringComparison.Ordinal));
            Assert.Equal(child, finding.Page);
        }

        /// <summary>Proves a child sitemap over the sitemap byte cap is reported as sitemap.unreadable naming the cap.</summary>
        [Fact]
        public async Task OversizeChildSitemap_ReportsUnreadable()
        {
            string child = Origin + "/sitemap-pages.xml";
            FakeHandler handler = SiteIndex(child)
                .Add(child, "<urlset>" + new string('x', 5000) + "</urlset>", "application/xml");

            SeoAuditResult result = await SeoAudit.CheckAsync(
                Origin + "/", Options(handler, options => options.MaxSitemapBytes = 1000));

            SeoFinding finding = Assert.Single(result.Report.Findings, entry => string.Equals(entry.Code, "sitemap.unreadable", StringComparison.Ordinal));
            Assert.Equal(child, finding.Page);
            Assert.Contains("1000 byte read cap", finding.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves a redirect target that cannot be fetched is reported as audit.sitemap-url.unreachable naming the
        /// target, so the loop check never stops silently.
        /// </summary>
        [Fact]
        public async Task RedirectTargetFails_ReportsUnreachable()
        {
            FakeHandler handler = Site(Origin + "/a")
                .AddRedirect(Origin + "/a", Origin + "/next", 301)
                .AddThrowing(Origin + "/next", new HttpRequestException("connection refused"));

            SeoAuditResult result = await SeoAudit.CheckAsync(Origin + "/", Options(handler));

            Assert.Single(result.Report.Findings, entry => string.Equals(entry.Code, "audit.sitemap-url.redirect", StringComparison.Ordinal));
            SeoFinding finding = Assert.Single(result.Report.Findings, entry => string.Equals(entry.Code, "audit.sitemap-url.unreachable", StringComparison.Ordinal));
            Assert.Equal(SeoSeverity.Error, finding.Severity);
            Assert.Equal(Origin + "/a", finding.Page);
            Assert.Contains("The redirect target " + Origin + "/next", finding.Message, StringComparison.Ordinal);
            Assert.Contains("connection refused", finding.Message, StringComparison.Ordinal);
        }

        private static bool IsLinkFinding(string code)
        {
            return code.StartsWith("audit.sitemap-url", StringComparison.Ordinal)
                || code.StartsWith("audit.canonical", StringComparison.Ordinal)
                || string.Equals(code, "audit.redirect-canonical-loop", StringComparison.Ordinal)
                || string.Equals(code, "audit.links.capped", StringComparison.Ordinal);
        }

        private static string Page(string? canonical)
        {
            if (canonical == null)
            {
                return "<html><head><title>Example page</title></head></html>";
            }
            return "<html><head><title>Example page</title><link rel=\"canonical\" href=\"" + canonical + "\"></head></html>";
        }

        private static string Sitemap(params string[] urls)
        {
            StringBuilder xml = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?><urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">");
            for (int i = 0; i < urls.Length; i++)
            {
                xml.Append("<url><loc>").Append(urls[i]).Append("</loc></url>");
            }
            xml.Append("</urlset>");
            return xml.ToString();
        }

        private static string Index(params string[] children)
        {
            StringBuilder xml = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?><sitemapindex xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">");
            for (int i = 0; i < children.Length; i++)
            {
                xml.Append("<sitemap><loc>").Append(children[i]).Append("</loc></sitemap>");
            }
            xml.Append("</sitemapindex>");
            return xml.ToString();
        }

        /// <summary>A site whose sitemap is an index of the given child sitemap URLs.</summary>
        private static FakeHandler SiteIndex(params string[] children)
        {
            return new FakeHandler()
                .Add(Origin + "/", Page(Origin + "/"))
                .Add(Origin + "/robots.txt", "User-agent: *\nAllow: /\n", "text/plain")
                .Add(Origin + "/sitemap.xml", Index(children), "application/xml")
                .Add(Origin + "/llms.txt", "# Example\n", "text/plain")
                .Add(Origin + "/llms.json", "{\"title\":\"Example\"}", "application/json")
                .Add(Origin + "/openai.json", "{\"products\":[]}", "application/json");
        }

        private static FakeHandler Site(params string[] sitemapUrls)
        {
            return new FakeHandler()
                .Add(Origin + "/", Page(Origin + "/"))
                .Add(Origin + "/robots.txt", "User-agent: *\nAllow: /\n", "text/plain")
                .Add(Origin + "/sitemap.xml", Sitemap(sitemapUrls), "application/xml")
                .Add(Origin + "/llms.txt", "# Example\n", "text/plain")
                .Add(Origin + "/llms.json", "{\"title\":\"Example\"}", "application/json")
                .Add(Origin + "/openai.json", "{\"products\":[]}", "application/json");
        }

        private static SeoAuditOptions Options(FakeHandler handler, Action<SeoAuditOptions>? configure = null)
        {
            SeoAuditOptions options = new SeoAuditOptions
            {
                Handler = handler,
                CheckMarkdown = false,
                ResolveHost = (_, _) => Task.FromResult<IReadOnlyList<IPAddress>>(new[] { IPAddress.Parse("93.184.216.34") }),
            };
            if (configure != null)
            {
                configure(options);
            }
            return options;
        }

        /// <summary>A fake site: exact URL answers, a default 404, a request log and an in-flight high water mark.</summary>
        private sealed class FakeHandler : HttpMessageHandler
        {
            private readonly Dictionary<string, Answer> _answers = new Dictionary<string, Answer>(StringComparer.Ordinal);
            private readonly object _sync = new object();
            private int _inFlight;
            private int _maxInFlight;

            internal List<string> Requests { get; } = new List<string>();

            internal int MaxInFlight
            {
                get
                {
                    lock (_sync)
                    {
                        return _maxInFlight;
                    }
                }
            }

            internal int RequestsTo(string url)
            {
                lock (_sync)
                {
                    int count = 0;
                    for (int i = 0; i < Requests.Count; i++)
                    {
                        if (string.Equals(Requests[i], url, StringComparison.Ordinal))
                        {
                            count++;
                        }
                    }
                    return count;
                }
            }

            internal FakeHandler Add(string url, string body, string contentType = "text/html")
            {
                _answers[url] = new Answer(body, contentType, 200, null, null, 0);
                return this;
            }

            internal FakeHandler AddDelayed(string url, string body, int delayMilliseconds)
            {
                _answers[url] = new Answer(body, "text/html", 200, null, null, delayMilliseconds);
                return this;
            }

            internal FakeHandler AddDelayedStatus(string url, int statusCode, int delayMilliseconds)
            {
                _answers[url] = new Answer(null, "text/plain", statusCode, null, null, delayMilliseconds);
                return this;
            }

            internal FakeHandler AddRedirect(string url, string location, int statusCode = 301)
            {
                _answers[url] = new Answer(null, "text/plain", statusCode, location, null, 0);
                return this;
            }

            internal FakeHandler AddThrowing(string url, Exception failure)
            {
                _answers[url] = new Answer(null, "text/plain", 0, null, failure, 0);
                return this;
            }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                string url = request.RequestUri == null ? string.Empty : request.RequestUri.ToString();
                lock (_sync)
                {
                    Requests.Add(url);
                    _inFlight++;
                    if (_inFlight > _maxInFlight)
                    {
                        _maxInFlight = _inFlight;
                    }
                }
                try
                {
                    Answer? answer;
                    if (!_answers.TryGetValue(url, out answer))
                    {
                        return new HttpResponseMessage(HttpStatusCode.NotFound);
                    }
                    if (answer.DelayMilliseconds > 0)
                    {
                        await Task.Delay(answer.DelayMilliseconds, cancellationToken).ConfigureAwait(false);
                    }
                    if (answer.Failure != null)
                    {
                        throw answer.Failure;
                    }
                    HttpResponseMessage response = new HttpResponseMessage((HttpStatusCode)answer.StatusCode);
                    if (answer.Location != null)
                    {
                        response.Headers.Location = new Uri(answer.Location, UriKind.Absolute);
                    }
                    else if (answer.Body != null)
                    {
                        response.Content = new StringContent(answer.Body, Encoding.UTF8, answer.ContentType);
                    }
                    return response;
                }
                finally
                {
                    lock (_sync)
                    {
                        _inFlight--;
                    }
                }
            }

            private sealed class Answer
            {
                internal Answer(string? body, string contentType, int statusCode, string? location, Exception? failure, int delayMilliseconds)
                {
                    Body = body;
                    ContentType = contentType;
                    StatusCode = statusCode;
                    Location = location;
                    Failure = failure;
                    DelayMilliseconds = delayMilliseconds;
                }

                internal string? Body { get; }

                internal string ContentType { get; }

                internal int StatusCode { get; }

                internal string? Location { get; }

                internal Exception? Failure { get; }

                internal int DelayMilliseconds { get; }
            }
        }
    }
}
