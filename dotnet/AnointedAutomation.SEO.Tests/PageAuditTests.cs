// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.SEO.Audit;
using Xunit;

namespace AnointedAutomation.SEO.Tests
{
    /// <summary>
    /// Proves the multi-page audit reads a sitemap or an explicit list, checks each page with the existing meta and head
    /// rules, honors the page cap and the concurrency setting, and reports the run summary the same way in both stacks.
    /// </summary>
    public sealed class PageAuditTests
    {
        private const string Origin = "https://example.com";

        private const string Description = "A description that is long enough to be complete: pricing, documentation and the API reference for Example.";

        private static string LongTitle
        {
            get { return new string('a', 62); }
        }

        /// <summary>Proves three sitemap pages land in order with the title and duplicate-description findings on the right pages.</summary>
        [Fact]
        public async Task ThreePages_FindingsOnRightPagesAndSummaryCounts()
        {
            Handler handler = Site(
                Origin + "/one", Page(LongTitle, "Short.", Origin + "/one"),
                Origin + "/two", Page("A complete page title for the second page", Description, Origin + "/two", "<meta name=\"description\" content=\"A second description that conflicts with the first one on this page.\">"),
                Origin + "/three", Page("A complete page title for the third page", Description, Origin + "/three"));
            handler.AddSitemap(Sitemap(Origin + "/one", Origin + "/two", Origin + "/three"));

            SitePageAuditResult result = await SeoAudit.CheckPagesAsync(
                Origin + "/", Options(handler), SitemapPages(Origin + "/one", Origin + "/two", Origin + "/three"));

            Assert.Equal(3, result.Pages.Count);
            Assert.Equal(Origin + "/one", result.Pages[0].Url);
            Assert.Contains(result.Pages[0].Findings, finding => string.Equals(finding.Code, "meta.title.long", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Pages[0].Findings, finding => string.Equals(finding.Code, "meta.description.multiple", StringComparison.Ordinal));
            Assert.Contains(result.Pages[1].Findings, finding => string.Equals(finding.Code, "meta.description.multiple", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Pages[1].Findings, finding => string.Equals(finding.Code, "meta.title.long", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Pages[2].Findings, finding => string.Equals(finding.Code, "meta.title.long", StringComparison.Ordinal));
            Assert.True(result.Pages[2].Score > result.Pages[0].Score);
            Assert.Equal(3, result.Summary.PagesAudited);
            Assert.Equal(0, result.Summary.PagesFailed);
        }

        /// <summary>Proves the cap fetches exactly MaxPages pages, reports the skipped count and adds the capped finding.</summary>
        [Fact]
        public async Task Cap25Of60_Fetches25SkipsAndCaps()
        {
            List<string> urls = new List<string>();
            Handler handler = Site();
            for (int i = 0; i < 60; i++)
            {
                string url = Origin + "/page-" + i;
                urls.Add(url);
                handler.Add(url, Page("A complete page title for page number " + i, Description, url));
            }
            handler.AddSitemap(Sitemap(urls.ToArray()));

            SitePageAuditResult result = await SeoAudit.CheckPagesAsync(
                Origin + "/", Options(handler, options => options.CheckLinks = false),
                new PageAuditOptions { Source = PageSource.Sitemap, MaxPages = 25 });

            Assert.Equal(25, result.Pages.Count);
            Assert.Equal(35, result.Summary.PagesSkippedByCap);
            Assert.Contains(result.Findings, finding => string.Equals(finding.Code, "audit.pages.capped", StringComparison.Ordinal));
            int pageRequests = 0;
            for (int i = 0; i < handler.Requests.Count; i++)
            {
                if (handler.Requests[i].Contains("/page-", StringComparison.Ordinal))
                {
                    pageRequests++;
                }
            }
            Assert.Equal(25, pageRequests);
        }

        /// <summary>Proves link integrity gets the capped page list, so a URL skipped by MaxPages is never requested.</summary>
        [Fact]
        public async Task Cap25Of60_WithLinkIntegrity_RequestsOnly25Pages()
        {
            List<string> urls = new List<string>();
            Handler handler = Site();
            for (int i = 0; i < 60; i++)
            {
                string url = Origin + "/page-" + i;
                urls.Add(url);
                handler.Add(url, Page("A complete page title for page number " + i, Description, url));
            }
            handler.AddSitemap(Sitemap(urls.ToArray()));

            SitePageAuditResult result = await SeoAudit.CheckPagesAsync(
                Origin + "/", Options(handler), new PageAuditOptions { Source = PageSource.Sitemap, MaxPages = 25 });

            Assert.Equal(25, result.Pages.Count);
            Assert.Equal(35, result.Summary.PagesSkippedByCap);
            int pageRequests = 0;
            for (int i = 0; i < handler.Requests.Count; i++)
            {
                if (handler.Requests[i].Contains("/page-", StringComparison.Ordinal))
                {
                    pageRequests++;
                }
            }
            Assert.Equal(25, pageRequests);
        }

        /// <summary>Proves MaxPages 0 is refused, not clamped.</summary>
        [Fact]
        public async Task MaxPagesZero_Throws()
        {
            Handler handler = Site();
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => SeoAudit.CheckPagesAsync(
                Origin + "/", Options(handler), new PageAuditOptions { Source = PageSource.Sitemap, MaxPages = 0 }));
        }

        /// <summary>Proves MaxPages 501 is refused, not clamped to the ceiling.</summary>
        [Fact]
        public async Task MaxPages501_Throws()
        {
            Handler handler = Site();
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => SeoAudit.CheckPagesAsync(
                Origin + "/", Options(handler), new PageAuditOptions { Source = PageSource.Sitemap, MaxPages = 501 }));
        }

        /// <summary>Proves an unset Source is refused, because no hidden default chooses the mode.</summary>
        [Fact]
        public async Task NullSource_Throws()
        {
            Handler handler = Site();
            await Assert.ThrowsAsync<ArgumentException>(() => SeoAudit.CheckPagesAsync(
                Origin + "/", Options(handler), new PageAuditOptions { MaxPages = 25 }));
        }

        /// <summary>Proves a list-mode URL on another host is never requested and yields the foreign-host finding.</summary>
        [Fact]
        public async Task ListModeForeignHost_NotRequested()
        {
            Handler handler = Site();
            handler.Add(Origin + "/one", Page("A complete page title for the first page", Description, Origin + "/one"));
            handler.Add(Origin + "/two", Page("A complete page title for the second page", Description, Origin + "/two"));

            SitePageAuditResult result = await SeoAudit.CheckPagesAsync(
                Origin + "/", Options(handler, options => options.CheckLinks = false),
                new PageAuditOptions
                {
                    Source = PageSource.List,
                    Urls = new[] { Origin + "/one", "https://other.example/page", Origin + "/two" },
                });

            Assert.Equal(2, result.Pages.Count);
            Assert.DoesNotContain(handler.Requests, request => request.Contains("other.example", StringComparison.Ordinal));
            Assert.Contains(result.Findings, finding => string.Equals(finding.Code, "audit.page.foreign-host", StringComparison.Ordinal));
        }

        /// <summary>Proves a 404 page reports unreachable and counts in pagesFailed.</summary>
        [Fact]
        public async Task NotFoundPage_UnreachableAndCountsFailed()
        {
            Handler handler = Site();
            handler.Add(Origin + "/missing", "missing", "text/plain", HttpStatusCode.NotFound);

            SitePageAuditResult result = await SeoAudit.CheckPagesAsync(
                Origin + "/", Options(handler, options => options.CheckLinks = false),
                new PageAuditOptions { Source = PageSource.List, Urls = new[] { Origin + "/missing" } });

            PageAuditEntry page = Assert.Single(result.Pages);
            Assert.Contains(page.Findings, finding => string.Equals(finding.Code, "audit.page.unreachable", StringComparison.Ordinal));
            Assert.Equal(1, result.Summary.PagesFailed);
        }

        /// <summary>Proves a redirect reports the final URL and the redirect count on the page entry.</summary>
        [Fact]
        public async Task RedirectedPage_ReportsRedirectedWithFinalUrl()
        {
            Handler handler = Site();
            handler.AddRedirect(Origin + "/old", Origin + "/new");
            handler.Add(Origin + "/new", Page("A complete page title for the new page", Description, Origin + "/new"));

            SitePageAuditResult result = await SeoAudit.CheckPagesAsync(
                Origin + "/", Options(handler, options => options.CheckLinks = false),
                new PageAuditOptions { Source = PageSource.List, Urls = new[] { Origin + "/old" } });

            PageAuditEntry page = result.Pages[0];
            Assert.Equal(Origin + "/new", page.FinalUrl);
            Assert.Equal(1, page.RedirectCount);
            Assert.Contains(page.Findings, finding => string.Equals(finding.Code, "audit.page.redirected", StringComparison.Ordinal));
        }

        /// <summary>Proves two pages with the same title produce one cross-page duplicate finding in the summary.</summary>
        [Fact]
        public async Task DuplicateTitles_OneCrossPageFinding()
        {
            Handler handler = Site();
            handler.Add(Origin + "/one", Page("A shared page title for two pages", Description, Origin + "/one"));
            handler.Add(Origin + "/two", Page("A shared page title for two pages", Description, Origin + "/two"));

            SitePageAuditResult result = await SeoAudit.CheckPagesAsync(
                Origin + "/", Options(handler, options => options.CheckLinks = false),
                new PageAuditOptions { Source = PageSource.List, Urls = new[] { Origin + "/one", Origin + "/two" } });

            int duplicates = 0;
            for (int i = 0; i < result.Summary.CrossPageFindings.Count; i++)
            {
                if (string.Equals(result.Summary.CrossPageFindings[i].Code, "meta.title.duplicate", StringComparison.Ordinal))
                {
                    duplicates++;
                }
            }
            Assert.Equal(1, duplicates);
        }

        /// <summary>Proves a redirect hop to a private address is refused before it is requested.</summary>
        [Fact]
        public async Task PrivateHop_NotRequestedAndBlocked()
        {
            Handler handler = Site();
            handler.AddRedirect(Origin + "/old", "http://127.0.0.1/private");

            SitePageAuditResult result = await SeoAudit.CheckPagesAsync(
                Origin + "/", Options(handler, options => options.CheckLinks = false),
                new PageAuditOptions { Source = PageSource.List, Urls = new[] { Origin + "/old" } });

            Assert.DoesNotContain(handler.Requests, request => request.Contains("127.0.0.1", StringComparison.Ordinal));
            Assert.Contains(result.Pages[0].Findings, finding => string.Equals(finding.Code, "audit.fetch.blocked", StringComparison.Ordinal));
        }

        /// <summary>Proves a 5 MB body is read only up to the page byte cap, never buffered whole.</summary>
        [Fact]
        public async Task OversizeBody_ReadOnlyToMaxPageBytes()
        {
            Handler handler = Site();
            handler.AddRaw(Origin + "/big", request => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new CountingContent(new string('x', 5_000_000)),
                RequestMessage = request,
            });

            SitePageAuditResult result = await SeoAudit.CheckPagesAsync(
                Origin + "/", Options(handler, options =>
                {
                    options.CheckLinks = false;
                    options.MaxPageBytes = 1000;
                }),
                new PageAuditOptions { Source = PageSource.List, Urls = new[] { Origin + "/big" } });

            Assert.Single(result.Pages);
            Assert.InRange(CountingContent.Read, 0, 1001);
        }

        /// <summary>Proves the page crawl never has more requests in flight than the configured concurrency.</summary>
        [Fact]
        public async Task ConcurrencyNeverExceedsSetting()
        {
            Handler handler = Site();
            List<string> urls = new List<string>();
            for (int i = 0; i < 8; i++)
            {
                string url = Origin + "/page-" + i;
                urls.Add(url);
                handler.Add(url, Page("A complete page title for page number " + i, Description, url));
            }
            handler.AddSitemap(Sitemap(urls.ToArray()));

            await SeoAudit.CheckPagesAsync(
                Origin + "/", Options(handler, options => options.CheckLinks = false),
                new PageAuditOptions { Source = PageSource.Sitemap, MaxPages = 8, Concurrency = 2 });

            Assert.InRange(handler.MaxInFlight, 1, 2);
        }

        /// <summary>Proves the page entries keep the sitemap order however the requests finish.</summary>
        [Fact]
        public async Task PageOrderEqualsSourceOrder()
        {
            Handler handler = Site();
            handler.Add(Origin + "/a", Page("A complete page title for the first page", Description, Origin + "/a"));
            handler.Add(Origin + "/b", Page("A complete page title for the second page", Description, Origin + "/b"));
            handler.Add(Origin + "/c", Page("A complete page title for the third page", Description, Origin + "/c"));

            SitePageAuditResult result = await SeoAudit.CheckPagesAsync(
                Origin + "/", Options(handler, options => options.CheckLinks = false),
                new PageAuditOptions { Source = PageSource.List, Urls = new[] { Origin + "/c", Origin + "/a", Origin + "/b" } });

            Assert.Equal(Origin + "/c", result.Pages[0].Url);
            Assert.Equal(Origin + "/a", result.Pages[1].Url);
            Assert.Equal(Origin + "/b", result.Pages[2].Url);
        }

        /// <summary>Proves two runs against the same fake site produce byte-identical JSON.</summary>
        [Fact]
        public async Task TwoRuns_ByteIdenticalJson()
        {
            Handler handler = Site();
            handler.Add(Origin + "/one", Page("A complete page title for the first page", Description, Origin + "/one"));
            handler.Add(Origin + "/two", Page("A complete page title for the second page", Description, Origin + "/two"));

            PageAuditOptions pages = new PageAuditOptions { Source = PageSource.List, Urls = new[] { Origin + "/one", Origin + "/two" } };
            SitePageAuditResult first = await SeoAudit.CheckPagesAsync(Origin + "/", Options(handler, options => options.CheckLinks = false), pages);
            SitePageAuditResult second = await SeoAudit.CheckPagesAsync(Origin + "/", Options(handler, options => options.CheckLinks = false), pages);

            string expected =
                """
                {
                  "url": "https://example.com/",
                  "score": 100,
                  "findings": [],
                  "pages": [
                    {
                      "url": "https://example.com/one",
                      "finalUrl": "https://example.com/one",
                      "statusCode": 200,
                      "redirectCount": 0,
                      "score": 100,
                      "findings": []
                    },
                    {
                      "url": "https://example.com/two",
                      "finalUrl": "https://example.com/two",
                      "statusCode": 200,
                      "redirectCount": 0,
                      "score": 100,
                      "findings": []
                    }
                  ],
                  "summary": {
                    "pagesAudited": 2,
                    "pagesSkippedByCap": 0,
                    "pagesFailed": 0,
                    "findingsBySeverity": {
                      "error": 0,
                      "warning": 0,
                      "info": 0
                    },
                    "topFindingCodes": [],
                    "worstPages": [
                      {
                        "url": "https://example.com/one",
                        "score": 100
                      },
                      {
                        "url": "https://example.com/two",
                        "score": 100
                      }
                    ],
                    "pageScoreAverage": 100,
                    "pageScoreMin": 100,
                    "crossPageFindings": [
                      {
                        "code": "meta.description.duplicate",
                        "severity": "warning",
                        "message": "Description is shared by 2 pages: https://example.com/one, https://example.com/two.",
                        "page": "https://example.com/one"
                      }
                    ]
                  }
                }
                """;

            Assert.Equal(expected, first.ToJson());
            Assert.Equal(first.ToJson(), second.ToJson());
        }

        /// <summary>Proves no page URL is requested twice when the link integrity step also runs.</summary>
        [Fact]
        public async Task WithLinkIntegrity_NoUrlRequestedTwice()
        {
            Handler handler = Site();
            handler.Add(Origin + "/one", Page("A complete page title for the first page", Description, Origin + "/one"));
            handler.Add(Origin + "/two", Page("A complete page title for the second page", Description, Origin + "/two"));
            handler.AddSitemap(Sitemap(Origin + "/one", Origin + "/two"));

            await SeoAudit.CheckPagesAsync(
                Origin + "/", Options(handler, options => options.CheckMarkdown = false),
                new PageAuditOptions { Source = PageSource.Sitemap, MaxPages = 2 });

            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < handler.Requests.Count; i++)
            {
                Assert.True(seen.Add(handler.Requests[i]), "Requested twice: " + handler.Requests[i]);
            }
        }

        /// <summary>Proves the single-page readable report is unchanged by the multi-page work.</summary>
        [Fact]
        public async Task CheckAsyncToText_Unchanged()
        {
            Handler handler = Site();
            handler.Add(Origin + "/", Page("A complete page title for the site", Description, Origin + "/"));

            SeoAuditResult result = await SeoAudit.CheckAsync(Origin + "/", Options(handler, options =>
            {
                options.CheckLinks = false;
                options.CheckMarkdown = false;
            }));
            string expected = string.Join(Environment.NewLine, new[]
            {
                "SEO audit https://example.com/: 100/100 (passed)",
                "Resources:",
                "  https://example.com/ -> 200 (text/html)",
                "  /robots.txt -> 200 (text/plain)",
                "  /sitemap.xml -> 200 (application/xml)",
                "  /llms.txt -> 200 (text/plain)",
                "  /llms.json -> 200 (application/json)",
                "  /openai.json -> 200 (application/json)",
            }) + Environment.NewLine;

            Assert.Equal(expected, result.ToText());
        }

        private static PageAuditOptions SitemapPages(params string[] urls)
        {
            return new PageAuditOptions { Source = PageSource.Sitemap, MaxPages = urls.Length };
        }

        private static SeoAuditOptions Options(Handler handler, Action<SeoAuditOptions>? configure = null)
        {
            SeoAuditOptions options = new SeoAuditOptions
            {
                Handler = handler,
                ResolveHost = (host, token) => Task.FromResult<IReadOnlyList<IPAddress>>(new IPAddress[] { IPAddress.Parse("93.184.216.34") }),
            };
            if (configure != null)
            {
                configure(options);
            }
            return options;
        }

        private static string Page(string title, string description, string canonical, string extraHead = "")
        {
            return "<html lang=\"en\"><head><title>" + title + "</title>"
                + "<meta name=\"description\" content=\"" + description + "\">"
                + "<link rel=\"canonical\" href=\"" + canonical + "\">"
                + "<meta name=\"robots\" content=\"index,follow\">"
                + "<meta property=\"og:title\" content=\"Example\"><meta property=\"og:description\" content=\"Pricing and docs.\">"
                + "<meta property=\"og:image\" content=\"https://example.com/og.png\"><meta name=\"twitter:card\" content=\"summary\">"
                + extraHead
                + "</head><body><script type=\"application/ld+json\">{\"@context\":\"https://schema.org\",\"@type\":\"WebPage\"}</script></body></html>";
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

        private static Handler Site(params string[] pagePairs)
        {
            Handler handler = new Handler();
            handler.Add(Origin + "/robots.txt", "User-agent: *\nAllow: /\nSitemap: https://example.com/sitemap.xml\nUser-agent: GPTBot\nDisallow: /\n", "text/plain");
            handler.Add(Origin + "/sitemap.xml", Sitemap(), "application/xml");
            handler.Add(Origin + "/llms.txt", "# Example\n", "text/plain");
            handler.Add(Origin + "/llms.json", "{\"title\":\"Example\"}", "application/json");
            handler.Add(Origin + "/openai.json", "{\"products\":[]}", "application/json");
            handler.AddRaw(Origin + "/", request =>
            {
                bool markdown = request.Headers.TryGetValues("Accept", out IEnumerable<string>? accept)
                    && string.Join(",", accept).Contains("text/markdown", StringComparison.OrdinalIgnoreCase);
                HttpResponseMessage answer = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(markdown ? "# Example\n" : Page("A complete page title for the site", Description, Origin + "/"), Encoding.UTF8),
                    RequestMessage = request,
                };
                answer.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(markdown ? "text/markdown" : "text/html");
                if (markdown)
                {
                    answer.Headers.Add("Vary", "Accept");
                }
                return answer;
            });
            for (int i = 0; i + 1 < pagePairs.Length; i += 2)
            {
                handler.Add(pagePairs[i], pagePairs[i + 1]);
            }
            return handler;
        }

        private sealed class Handler : HttpMessageHandler
        {
            private readonly object _lock = new object();
            private readonly Dictionary<string, Func<HttpRequestMessage, HttpResponseMessage>> _routes =
                new Dictionary<string, Func<HttpRequestMessage, HttpResponseMessage>>(StringComparer.Ordinal);
            private int _inFlight;

            internal List<string> Requests { get; } = new List<string>();

            internal int MaxInFlight { get; private set; }

            internal Handler Add(string url, string body, string contentType = "text/html", HttpStatusCode status = HttpStatusCode.OK)
            {
                return AddRaw(url, request =>
                {
                    HttpResponseMessage answer = new HttpResponseMessage(status)
                    {
                        Content = new StringContent(body, Encoding.UTF8),
                        RequestMessage = request,
                    };
                    answer.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
                    return answer;
                });
            }

            internal Handler AddRedirect(string url, string location)
            {
                return AddRaw(url, request =>
                {
                    HttpResponseMessage answer = new HttpResponseMessage(HttpStatusCode.MovedPermanently)
                    {
                        RequestMessage = request,
                    };
                    answer.Headers.Location = new Uri(location);
                    return answer;
                });
            }

            internal Handler AddSitemap(string xml)
            {
                return Add(Origin + "/sitemap.xml", xml, "application/xml");
            }

            internal Handler AddRaw(string url, Func<HttpRequestMessage, HttpResponseMessage> respond)
            {
                lock (_lock)
                {
                    _routes[url] = respond;
                }
                return this;
            }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                string url = request.RequestUri == null ? string.Empty : request.RequestUri.ToString();
                lock (_lock)
                {
                    Requests.Add(url);
                    _inFlight++;
                    if (_inFlight > MaxInFlight)
                    {
                        MaxInFlight = _inFlight;
                    }
                }
                try
                {
                    await Task.Delay(2, cancellationToken).ConfigureAwait(false);
                    Func<HttpRequestMessage, HttpResponseMessage>? respond;
                    lock (_lock)
                    {
                        _routes.TryGetValue(url, out respond);
                    }
                    if (respond == null)
                    {
                        return new HttpResponseMessage(HttpStatusCode.NotFound)
                        {
                            Content = new StringContent("missing", Encoding.UTF8),
                            RequestMessage = request,
                        };
                    }
                    return respond(request);
                }
                finally
                {
                    lock (_lock)
                    {
                        _inFlight--;
                    }
                }
            }
        }

        private sealed class CountingContent : HttpContent
        {
            private readonly byte[] _bytes;

            internal CountingContent(string body)
            {
                _bytes = Encoding.UTF8.GetBytes(body);
                Headers.ContentType = new MediaTypeHeaderValue("text/html");
            }

            internal static int Read;

            protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
            {
                return stream.WriteAsync(_bytes, 0, _bytes.Length);
            }

            protected override bool TryComputeLength(out long length)
            {
                length = _bytes.Length;
                return true;
            }

            protected override Task<Stream> CreateContentReadStreamAsync(CancellationToken cancellationToken)
            {
                Read = 0;
                return Task.FromResult<Stream>(new CountingStream(_bytes));
            }
        }

        private sealed class CountingStream : Stream
        {
            private readonly byte[] _bytes;
            private int _position;

            internal CountingStream(byte[] bytes)
            {
                _bytes = bytes;
            }

            public override bool CanRead { get { return true; } }

            public override bool CanSeek { get { return false; } }

            public override bool CanWrite { get { return false; } }

            public override long Length { get { throw new NotSupportedException(); } }

            public override long Position { get { throw new NotSupportedException(); } set { throw new NotSupportedException(); } }

            public override void Flush()
            {
            }

            public override int Read(byte[] buffer, int offset, int count)
            {
                return ReadCore(buffer.AsSpan(offset, count));
            }

            public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            {
                return Task.FromResult(ReadCore(buffer.AsSpan(offset, count)));
            }

            public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            {
                return new ValueTask<int>(ReadCore(buffer.Span));
            }

            public override long Seek(long offset, SeekOrigin origin)
            {
                throw new NotSupportedException();
            }

            public override void SetLength(long value)
            {
                throw new NotSupportedException();
            }

            public override void Write(byte[] buffer, int offset, int count)
            {
                throw new NotSupportedException();
            }

            private int ReadCore(Span<byte> buffer)
            {
                int count = Math.Min(buffer.Length, _bytes.Length - _position);
                _bytes.AsSpan(_position, count).CopyTo(buffer);
                _position += count;
                CountingContent.Read = _position;
                return count;
            }
        }
    }
}
