// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.SEO.Audit;
using Xunit;

namespace AnointedAutomation.SEO.Tests
{
    /// <summary>Proves the audit reads the conventional resources and scores what it finds.</summary>
    public sealed class AuditTests
    {

        /// <summary>A body exactly at the cap is complete, so it is validated as usual.</summary>
        [Fact]
        public async Task AFileExactlyAtItsCapIsValidated()
        {
            string json = "{\"title\":";
            StubHandler handler = new StubHandler()
                .Add("https://example.com/", "<html><head><title>Example</title></head></html>", "text/html")
                .Add("https://example.com/llms.json", json, "application/json");

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", Options(handler, options => options.MaxFileBytes = Encoding.UTF8.GetByteCount(json)));

            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "llms.json.invalid", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Report.Findings, finding => string.Equals(finding.Code, "audit.file.over_cap", StringComparison.Ordinal));
        }

        /// <summary>An agent file cut at its cap is reported as over the cap and not validated, never as invalid.</summary>
        [Fact]
        public async Task AFileOverItsCapIsWarnedAndNotValidated()
        {
            StubHandler handler = new StubHandler()
                .Add("https://example.com/", "<html><head><title>Example</title></head></html>", "text/html")
                .Add("https://example.com/llms.json", "{\"title\":\"" + new string('x', 200) + "\"}", "application/json");

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", Options(handler, options => options.MaxFileBytes = 64));

            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "audit.file.over_cap", StringComparison.Ordinal)
                && finding.Severity == SeoSeverity.Warning
                && string.Equals(finding.Page, "/llms.json", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Report.Findings, finding => string.Equals(finding.Code, "llms.json.invalid", StringComparison.Ordinal));
        }

        /// <summary>The page and each agent file are read only up to their byte limits.</summary>
        [Fact]
        public async Task BodiesAreReadOnlyToTheByteLimits()
        {
            CountingHandler handler = new CountingHandler(4096);
            SeoAuditOptions options = Options(handler, policy =>
            {
                policy.MaxPageBytes = 64;
                policy.MaxFileBytes = 32;
            });

            await SeoAudit.CheckAsync("https://example.com/", options);

            // Each read stops at the cap plus one probe byte, which tells a cut body from a complete one.
            Assert.Equal(65, handler.Read["https://example.com/"]);
            Assert.Equal(33, handler.Read["https://example.com/robots.txt"]);
            Assert.Equal(33, handler.Read["https://example.com/openai.json"]);
        }

        /// <summary>The caller's own cancellation is not turned into a finding.</summary>
        [Fact]
        public async Task CallerCancellationPropagates()
        {
            using (CancellationTokenSource cancellation = new CancellationTokenSource())
            {
                await cancellation.CancelAsync();
                ThrowingHandler handler = new ThrowingHandler(new TaskCanceledException("cancelled"));

                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => SeoAudit.CheckAsync("https://example.com/", Options(handler), cancellation.Token));
            }
        }
        /// <summary>A complete site passes the audit with no errors and no concrete-file findings.</summary>
        [Fact]
        public async Task CompleteSitePasses()
        {
            StubHandler handler = new StubHandler()
                .Add("https://example.com/", "<html lang=\"en\"><head><title>Example pricing, documentation and API reference</title><meta name=\"description\" content=\"Pricing, documentation and the API reference for Example, with guides, limits and worked examples.\"><link rel=\"canonical\" href=\"https://example.com/\"><meta name=\"robots\" content=\"index,follow\"><meta property=\"og:title\" content=\"Example\"><meta property=\"og:description\" content=\"Pricing and docs.\"><meta property=\"og:url\" content=\"https://example.com/\"><meta property=\"og:type\" content=\"website\"><meta property=\"og:image\" content=\"https://example.com/og.png\"><meta name=\"twitter:card\" content=\"summary\"><link rel=\"alternate\" hreflang=\"en\" href=\"https://example.com/\"></head><body><script type=\"application/ld+json\">{\"@context\":\"https://schema.org\",\"@type\":\"WebSite\",\"name\":\"Example\"}</script></body></html>", "text/html")
                .Add("https://example.com/robots.txt", "User-agent: *\nAllow: /\nSitemap: https://example.com/sitemap.xml\nUser-agent: GPTBot\nDisallow: /\n", "text/plain")
                .Add("https://example.com/sitemap.xml", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\"><url><loc>https://example.com/</loc></url></urlset>", "application/xml")
                .Add("https://example.com/llms.txt", "# Example\n\n> Pricing and docs.\n\n## Docs\n\n- [Guide](https://example.com/docs): Getting started.\n", "text/plain")
                .Add("https://example.com/llms.json", "{\"title\":\"Example\",\"sections\":[]}", "application/json")
                .Add("https://example.com/openai.json", "{\"products\":[]}", "application/json")
                .Add("https://example.com/", "# Example\n", "text/markdown", "Accept", "text/markdown");

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", Options(handler));

            Assert.True(result.Report.Passed);
            Assert.Equal(100, result.Report.Score);
            Assert.Contains(result.Resources, resource => string.Equals(resource.Path, "/sitemap.xml", StringComparison.Ordinal) && resource.Found);
            Assert.Contains(result.Resources, resource => string.Equals(resource.Path, "/openai.json", StringComparison.Ordinal) && resource.Found);
        }

        /// <summary>An SPA catch-all that answers 200 with its HTML page is a soft 404, not an agent file.</summary>
        [Fact]
        public async Task HtmlCatchAllIsASoftNotFound()
        {
            const string page = "<!DOCTYPE html><html><head><title>App</title></head><body><div id=\"root\"></div></body></html>";
            StubHandler handler = new StubHandler()
                .Add("https://example.com/", "<html><head><title>Example</title></head></html>", "text/html")
                .Add("https://example.com/robots.txt", page, "text/html")
                .Add("https://example.com/sitemap.xml", "<html><head><title>App</title></head></html>", "text/plain")
                .Add("https://example.com/llms.txt", "<!doctype html><html></html>", "application/octet-stream")
                .Add("https://example.com/llms.json", "<html></html>", "text/html");

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", Options(handler));

            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "audit.robots.soft-404", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Warning);
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "audit.sitemap.soft-404", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Warning);
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "audit.llms.soft-404", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Info);
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "audit.llms-json.soft-404", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Info);
            Assert.DoesNotContain(result.Report.Findings, finding => string.Equals(finding.Code, "audit.robots.missing", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Report.Findings, finding => string.Equals(finding.Code, "robots.ai-policy.missing", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Report.Findings, finding => string.Equals(finding.Code, "sitemap.root.invalid", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Report.Findings, finding => string.Equals(finding.Code, "llms.title.missing", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Report.Findings, finding => string.Equals(finding.Code, "llms.json.invalid", StringComparison.Ordinal));
        }

        /// <summary>A sitemap that is neither a urlset nor an index is an error, and bad JSON-LD is reported.</summary>
        [Fact]
        public async Task InvalidFilesAreReported()
        {
            StubHandler handler = new StubHandler()
                .Add("https://example.com/", "<html><head><title>Example</title></head><body><script type=\"application/ld+json\">{not json}</script></body></html>", "text/html")
                .Add("https://example.com/sitemap.xml", "<not-a-sitemap/>", "text/plain");

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", Options(handler));

            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "sitemap.root.invalid", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Error);
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "jsonld.block.invalid", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Error);
        }

        /// <summary>An I/O failure while reading is reported with its message.</summary>
        [Fact]
        public async Task IoFailureIsReportedWithItsMessage()
        {
            ThrowingHandler handler = new ThrowingHandler(new IOException("stream closed early"));

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", Options(handler));

            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "audit.page.unreachable", StringComparison.Ordinal)
                && finding.Message.Contains("stream closed early", StringComparison.Ordinal));
        }

        /// <summary>Missing files are reported, and a broken page is an error.</summary>
        [Fact]
        public async Task MissingFilesAreReported()
        {
            StubHandler handler = new StubHandler()
                .Add("https://example.com/", "<html><head></head><body></body></html>", "text/html");

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", Options(handler));

            Assert.False(result.Report.Passed);
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "jsonld.missing", StringComparison.Ordinal));
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "audit.robots.missing", StringComparison.Ordinal));
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "audit.sitemap.missing", StringComparison.Ordinal));
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "feed.missing", StringComparison.Ordinal));
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "markdown.negotiation.missing", StringComparison.Ordinal));
        }

        /// <summary>A byte cap that is not positive is refused before any request.</summary>
        [Theory]
        [InlineData(0, 1, 1)]
        [InlineData(1, 0, 1)]
        [InlineData(1, 1, 0)]
        [InlineData(1, 1, -1)]
        public async Task NonPositiveCapsAreRefused(int page, int file, int sitemap)
        {
            StubHandler handler = new StubHandler();
            SeoAuditOptions options = Options(handler, policy =>
            {
                policy.MaxPageBytes = page;
                policy.MaxFileBytes = file;
                policy.MaxSitemapBytes = sitemap;
            });

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => SeoAudit.CheckAsync("https://example.com/", options));
            Assert.Empty(handler.Requests);
        }

        /// <summary>A document that starts with the expected marker but is malformed still fails, and any catalogued bot counts.</summary>
        [Fact]
        public async Task PrefixedMalformedFilesAreReported()
        {
            StubHandler handler = new StubHandler()
                .Add("https://example.com/", "<html><head><title>Example</title></head><body><script type=\"application/ld+json\">{\"@context\":\"https://schema.org\",\"@type\":\"WebSite\"}</script></body></html>", "text/html")
                .Add("https://example.com/robots.txt", "User-agent: OAI-SearchBot\nAllow: /\nSitemap: https://example.com/sitemap.xml\n", "text/plain")
                .Add("https://example.com/sitemap.xml", "<?xml version=\"1.0\"?><urlset><url><loc>https://example.com/</loc></url>", "application/xml")
                .Add("https://example.com/llms.txt", "# Example\n", "text/plain")
                .Add("https://example.com/llms.json", "{\"title\":", "application/json");

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", Options(handler));

            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "sitemap.invalid", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Error);
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "llms.json.invalid", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Warning);
            Assert.DoesNotContain(result.Report.Findings, finding => string.Equals(finding.Code, "robots.ai-policy.missing", StringComparison.Ordinal));
        }

        /// <summary>Loopback, private, link-local and internal names are refused before any request is sent.</summary>
        [Theory]
        [InlineData("http://127.0.0.1/")]
        [InlineData("http://10.1.2.3/")]
        [InlineData("http://172.16.9.9/")]
        [InlineData("http://192.168.0.10/")]
        [InlineData("http://169.254.169.254/latest/meta-data/")]
        [InlineData("http://[::1]/")]
        [InlineData("http://[fd00::1]/")]
        [InlineData("http://[fe80::1]/")]
        [InlineData("http://[::ffff:192.168.0.1]/")]
        [InlineData("http://[64:ff9b::7f00:1]/")]
        [InlineData("http://[2002:7f00:1::]/")]
        [InlineData("http://[::7f00:1]/")]
        [InlineData("http://localhost/")]
        [InlineData("http://metadata.google.internal/")]
        public async Task PrivateTargetsAreBlocked(string target)
        {
            StubHandler handler = new StubHandler();
            SeoAuditResult result = await SeoAudit.CheckAsync(target, Options(handler));

            Assert.Empty(handler.Requests);
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "audit.fetch.blocked", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Error);
        }

        /// <summary>A redirect loop reports how it ended.</summary>
        [Fact]
        public async Task RedirectLimitIsNamedInTheFinding()
        {
            StubHandler handler = new StubHandler()
                .AddRedirect("https://example.com/", "https://example.com/again")
                .AddRedirect("https://example.com/again", "https://example.com/again");

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", Options(handler, options => options.MaxRedirects = 2));

            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "audit.page.unreachable", StringComparison.Ordinal)
                && finding.Message.Contains("redirected more than 2 times", StringComparison.Ordinal));
        }

        /// <summary>A redirect loop ends at the configured limit instead of running forever.</summary>
        [Fact]
        public async Task RedirectLoopsAreBounded()
        {
            StubHandler handler = new StubHandler()
                .AddRedirect("https://example.com/", "https://example.com/again")
                .AddRedirect("https://example.com/again", "https://example.com/again");

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", Options(handler, options => options.MaxRedirects = 2));

            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "audit.page.unreachable", StringComparison.Ordinal));
            Assert.True(handler.Requests.Count <= 12);
        }

        /// <summary>A redirect to a loopback host is refused before that host is requested.</summary>
        [Fact]
        public async Task RedirectToAPrivateTargetIsBlocked()
        {
            StubHandler handler = new StubHandler()
                .AddRedirect("https://example.com/", "http://127.0.0.1:9000/admin");

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", Options(handler));

            Assert.DoesNotContain(handler.Requests, request => request.Contains("127.0.0.1", StringComparison.Ordinal));
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "audit.fetch.blocked", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Report.Findings, finding => string.Equals(finding.Code, "audit.page.unreachable", StringComparison.Ordinal));
        }

        /// <summary>A relative URL is rejected before any request is made.</summary>
        [Fact]
        public async Task RelativeUrlIsRejected()
        {
            await Assert.ThrowsAsync<ArgumentException>(() => SeoAudit.CheckAsync("/pricing", Options(new StubHandler())));
        }

        /// <summary>A name that resolves to a NAT64 or 6to4 address hiding a loopback IPv4 address is refused.</summary>
        [Theory]
        [InlineData("64:ff9b::7f00:1")]
        [InlineData("2002:7f00:1::")]
        public async Task ResolvedEmbeddedPrivateAddressesAreBlocked(string answer)
        {
            StubHandler handler = new StubHandler();
            SeoAuditOptions options = Options(handler);
            options.ResolveHost = (_, _) => Task.FromResult<IReadOnlyList<IPAddress>>(new[] { IPAddress.Parse(answer) });

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", options);

            Assert.Empty(handler.Requests);
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "audit.fetch.blocked", StringComparison.Ordinal));
        }

        /// <summary>A resolver failure is a refusal, not a pass.</summary>
        [Fact]
        public async Task ResolverFailureIsBlocked()
        {
            StubHandler handler = new StubHandler();
            SeoAuditOptions options = Options(handler);
            options.ResolveHost = (_, _) => throw new SocketException();

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", options);

            Assert.Empty(handler.Requests);
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "audit.fetch.blocked", StringComparison.Ordinal)
                && finding.Message.Contains("could not be resolved", StringComparison.Ordinal));
            Assert.Contains("could not be resolved", result.Resources[0].Failure, StringComparison.Ordinal);
        }

        /// <summary>The result renders readable text and JSON with the score and the findings.</summary>
        [Fact]
        public async Task ResultRendersTextAndJson()
        {
            StubHandler handler = new StubHandler();
            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", Options(handler));

            string text = result.ToText();
            string json = result.ToJson();

            Assert.Contains("SEO audit https://example.com/", text);
            Assert.Contains("audit.page.unreachable", text);
            Assert.Contains("\"score\"", json);
            Assert.Contains("audit.page.unreachable", json);
        }

        /// <summary>A sitemap over its cap is a Warning that it was not validated, not a sitemap.invalid Error.</summary>
        [Fact]
        public async Task SitemapOverItsCapIsNotValidatedAndNotInvalid()
        {
            StringBuilder sitemap = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?><urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">");
            for (int i = 0; i < 100; i++)
            {
                sitemap.Append("<url><loc>https://example.com/page-").Append(i).Append("</loc></url>");
            }
            sitemap.Append("</urlset>");
            StubHandler handler = new StubHandler()
                .Add("https://example.com/", "<html><head><title>Example</title></head></html>", "text/html")
                .Add("https://example.com/sitemap.xml", sitemap.ToString(), "application/xml");

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", Options(handler, policy => policy.MaxSitemapBytes = 512));

            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "audit.file.over_cap", StringComparison.Ordinal)
                && finding.Severity == SeoSeverity.Warning
                && string.Equals(finding.Page, "/sitemap.xml", StringComparison.Ordinal)
                && finding.Message.Contains("not validated", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Report.Findings, finding => string.Equals(finding.Code, "sitemap.invalid", StringComparison.Ordinal));
        }

        /// <summary>The sitemap has its own 50 MB protocol cap, so a sitemap over the agent-file cap is still validated.</summary>
        [Fact]
        public async Task SitemapUsesItsOwnProtocolCap()
        {
            StringBuilder sitemap = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?><urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">");
            for (int i = 0; i < 100; i++)
            {
                sitemap.Append("<url><loc>https://example.com/page-").Append(i).Append("</loc></url>");
            }
            sitemap.Append("</urlset>");
            StubHandler handler = new StubHandler()
                .Add("https://example.com/", "<html><head><title>Example</title></head></html>", "text/html")
                .Add("https://example.com/sitemap.xml", sitemap.ToString(), "application/xml");

            SeoAuditOptions options = Options(handler, policy => policy.MaxFileBytes = 256);
            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", options);

            Assert.Equal(52428800, options.MaxSitemapBytes);
            Assert.Equal(AnointedAutomation.SEO.Sitemaps.SitemapBuilder.ProtocolMaxBytes, options.MaxSitemapBytes);
            Assert.DoesNotContain(result.Report.Findings, finding => string.Equals(finding.Page, "/sitemap.xml", StringComparison.Ordinal));
        }

        /// <summary>A timeout that is not the caller's cancellation is reported as a timeout with its message.</summary>
        [Fact]
        public async Task TimeoutIsReportedWithItsMessage()
        {
            ThrowingHandler handler = new ThrowingHandler(new TaskCanceledException("the request took too long"));

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", Options(handler));

            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "audit.page.unreachable", StringComparison.Ordinal)
                && finding.Message.Contains("timed out", StringComparison.Ordinal)
                && finding.Message.Contains("the request took too long", StringComparison.Ordinal));
        }

        /// <summary>A transport failure carries its message into the findings, the resources and the JSON.</summary>
        [Fact]
        public async Task TransportFailureMessageIsReported()
        {
            ThrowingHandler handler = new ThrowingHandler(new HttpRequestException("connection reset by peer"));

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", Options(handler));

            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "audit.page.unreachable", StringComparison.Ordinal)
                && finding.Severity == SeoSeverity.Error
                && finding.Message.Contains("connection reset by peer", StringComparison.Ordinal));
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "audit.fetch.failed", StringComparison.Ordinal)
                && finding.Severity == SeoSeverity.Warning
                && string.Equals(finding.Page, "/robots.txt", StringComparison.Ordinal)
                && finding.Message.Contains("connection reset by peer", StringComparison.Ordinal));
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "audit.fetch.failed", StringComparison.Ordinal)
                && string.Equals(finding.Page, "/openai.json", StringComparison.Ordinal));
            Assert.DoesNotContain(result.Report.Findings, finding => string.Equals(finding.Code, "audit.robots.missing", StringComparison.Ordinal));
            Assert.Equal("connection reset by peer", result.Resources[0].Failure);
            Assert.Contains("connection reset by peer", result.ToText(), StringComparison.Ordinal);
            Assert.Contains("\"failure\": \"connection reset by peer\"", result.ToJson(), StringComparison.Ordinal);
        }

        /// <summary>The scored audit reads X-Robots-Tag from the page response.</summary>
        [Fact]
        public async Task XRobotsTagIsScored()
        {
            StubHandler handler = new StubHandler()
                .Add("https://example.com/", "<html><head><title>Example</title></head></html>", "text/html", xRobotsTag: "noindex, nofollow");

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", Options(handler));

            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "meta.xrobots.noindex", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Info);
            Assert.Contains(result.Report.Findings, finding => string.Equals(finding.Code, "meta.xrobots.nofollow", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Warning);
        }

        private static SeoAuditOptions Options(HttpMessageHandler handler, Action<SeoAuditOptions>? configure = null)
        {
            SeoAuditOptions options = new SeoAuditOptions
            {
                Handler = handler,
                ResolveHost = (_, _) => Task.FromResult<IReadOnlyList<IPAddress>>(new[] { IPAddress.Parse("93.184.216.34") }),
            };
            if (configure != null)
            {
                configure(options);
            }
            return options;
        }

        private sealed class CountingContent : HttpContent
        {
            private readonly byte[] _bytes;
            private readonly Dictionary<string, int> _read;
            private readonly string _url;

            internal CountingContent(string body, string url, Dictionary<string, int> read)
            {
                _bytes = Encoding.UTF8.GetBytes(body);
                _url = url;
                _read = read;
                Headers.ContentType = new MediaTypeHeaderValue("text/plain");
            }

            protected override Task<Stream> CreateContentReadStreamAsync(CancellationToken cancellationToken)
            {
                return Task.FromResult<Stream>(new CountingStream(_bytes, _url, _read));
            }

            protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
            {
                return stream.WriteAsync(_bytes, 0, _bytes.Length);
            }

            protected override bool TryComputeLength(out long length)
            {
                length = _bytes.Length;
                return true;
            }
        }

        private sealed class CountingHandler : HttpMessageHandler
        {
            private readonly int _size;

            internal CountingHandler(int size)
            {
                _size = size;
            }

            internal Dictionary<string, int> Read { get; } = new Dictionary<string, int>(StringComparer.Ordinal);

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                string url = request.RequestUri == null ? string.Empty : request.RequestUri.ToString();
                CountingContent content = new CountingContent(new string('x', _size), url, Read);
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content, RequestMessage = request });
            }
        }

        private sealed class CountingStream : Stream
        {
            private readonly byte[] _bytes;
            private readonly Dictionary<string, int> _read;
            private readonly string _url;
            private int _position;

            internal CountingStream(byte[] bytes, string url, Dictionary<string, int> read)
            {
                _bytes = bytes;
                _url = url;
                _read = read;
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
                _read[_url] = _position;
                return count;
            }
        }

        private sealed class StubAnswer
        {
            internal StubAnswer(string body, string contentType, string? vary, string? xRobotsTag)
            {
                Body = body;
                ContentType = contentType;
                Vary = vary;
                XRobotsTag = xRobotsTag;
            }

            internal string Body { get; }
            internal string ContentType { get; }
            internal string? Vary { get; }
            internal string? XRobotsTag { get; }
        }

        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly Dictionary<string, StubAnswer> _answers = new Dictionary<string, StubAnswer>(StringComparer.Ordinal);
            private readonly Dictionary<string, StubRedirect> _redirects = new Dictionary<string, StubRedirect>(StringComparer.Ordinal);

            internal List<string> Requests { get; } = new List<string>();

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                string key = request.RequestUri == null ? string.Empty : request.RequestUri.ToString();
                Requests.Add(key);
                if (_redirects.TryGetValue(key, out StubRedirect? redirect))
                {
                    HttpResponseMessage moved = new HttpResponseMessage((HttpStatusCode)redirect.StatusCode) { RequestMessage = request };
                    moved.Headers.Location = new Uri(redirect.Location, UriKind.Absolute);
                    return Task.FromResult(moved);
                }
                string? accept = request.Headers.Accept.Count > 0 ? request.Headers.Accept.ToString() : null;
                StubAnswer? answer;
                if (accept != null && _answers.TryGetValue(key + " " + accept, out StubAnswer? negotiated))
                {
                    answer = negotiated;
                }
                else
                {
                    _answers.TryGetValue(key, out answer);
                }
                if (answer == null)
                {
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
                }
                HttpResponseMessage response = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(answer.Body, Encoding.UTF8, answer.ContentType),
                };
                if (answer.Vary != null)
                {
                    response.Headers.TryAddWithoutValidation("Vary", answer.Vary);
                }
                if (answer.XRobotsTag != null)
                {
                    response.Headers.TryAddWithoutValidation("X-Robots-Tag", answer.XRobotsTag);
                }
                return Task.FromResult(response);
            }

            internal StubHandler Add(string url, string body, string contentType, string? vary = null, string? accept = null, string? xRobotsTag = null)
            {
                _answers[accept == null ? url : url + " " + accept] = new StubAnswer(body, contentType, vary, xRobotsTag);
                return this;
            }

            internal StubHandler AddRedirect(string url, string location, int statusCode = 302)
            {
                _redirects[url] = new StubRedirect(location, statusCode);
                return this;
            }
        }

        private sealed class StubRedirect
        {
            internal StubRedirect(string location, int statusCode)
            {
                Location = location;
                StatusCode = statusCode;
            }

            internal string Location { get; }

            internal int StatusCode { get; }
        }

        private sealed class ThrowingHandler : HttpMessageHandler
        {
            private readonly Exception _failure;

            internal ThrowingHandler(Exception failure)
            {
                _failure = failure;
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Task.FromException<HttpResponseMessage>(_failure);
            }
        }
    }
}
