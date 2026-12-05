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
    /// <summary>Proves the audit reads the conventional resources and scores what it finds.</summary>
    public sealed class AuditTests
    {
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

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", new HttpClient(handler));

            Assert.True(result.Report.Passed);
            Assert.Equal(100, result.Report.Score);
            Assert.Contains(result.Resources, resource => resource.Path == "/sitemap.xml" && resource.Found);
            Assert.Contains(result.Resources, resource => resource.Path == "/openai.json" && resource.Found);
        }

        /// <summary>Missing files are reported, and a broken page is an error.</summary>
        [Fact]
        public async Task MissingFilesAreReported()
        {
            StubHandler handler = new StubHandler()
                .Add("https://example.com/", "<html><head></head><body></body></html>", "text/html");

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", new HttpClient(handler));

            Assert.False(result.Report.Passed);
            Assert.Contains(result.Report.Findings, finding => finding.Code == "jsonld.missing");
            Assert.Contains(result.Report.Findings, finding => finding.Code == "audit.robots.missing");
            Assert.Contains(result.Report.Findings, finding => finding.Code == "audit.sitemap.missing");
            Assert.Contains(result.Report.Findings, finding => finding.Code == "feed.missing");
            Assert.Contains(result.Report.Findings, finding => finding.Code == "markdown.negotiation.missing");
        }

        /// <summary>A sitemap that is neither a urlset nor an index is an error, and bad JSON-LD is reported.</summary>
        [Fact]
        public async Task InvalidFilesAreReported()
        {
            StubHandler handler = new StubHandler()
                .Add("https://example.com/", "<html><head><title>Example</title></head><body><script type=\"application/ld+json\">{not json}</script></body></html>", "text/html")
                .Add("https://example.com/sitemap.xml", "<not-a-sitemap/>", "text/plain");

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", new HttpClient(handler));

            Assert.Contains(result.Report.Findings, finding => finding.Code == "sitemap.root.invalid" && finding.Severity == SeoSeverity.Error);
            Assert.Contains(result.Report.Findings, finding => finding.Code == "jsonld.block.invalid" && finding.Severity == SeoSeverity.Error);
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

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", new HttpClient(handler));

            Assert.Contains(result.Report.Findings, finding => finding.Code == "sitemap.invalid" && finding.Severity == SeoSeverity.Error);
            Assert.Contains(result.Report.Findings, finding => finding.Code == "llms.json.invalid" && finding.Severity == SeoSeverity.Warning);
            Assert.DoesNotContain(result.Report.Findings, finding => finding.Code == "robots.ai-policy.missing");
        }

        /// <summary>The scored audit reads X-Robots-Tag from the page response.</summary>
        [Fact]
        public async Task XRobotsTagIsScored()
        {
            StubHandler handler = new StubHandler()
                .Add("https://example.com/", "<html><head><title>Example</title></head></html>", "text/html", xRobotsTag: "noindex, nofollow");

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", new HttpClient(handler));

            Assert.Contains(result.Report.Findings, finding => finding.Code == "meta.xrobots.noindex" && finding.Severity == SeoSeverity.Info);
            Assert.Contains(result.Report.Findings, finding => finding.Code == "meta.xrobots.nofollow" && finding.Severity == SeoSeverity.Warning);
        }

        /// <summary>The result renders readable text and JSON with the score and the findings.</summary>
        [Fact]
        public async Task ResultRendersTextAndJson()
        {
            StubHandler handler = new StubHandler();
            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", new HttpClient(handler));

            string text = result.ToText();
            string json = result.ToJson();

            Assert.Contains("SEO audit https://example.com/", text);
            Assert.Contains("audit.page.unreachable", text);
            Assert.Contains("\"score\"", json);
            Assert.Contains("audit.page.unreachable", json);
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

            SeoAuditResult result = await SeoAudit.CheckAsync("https://example.com/", new HttpClient(handler));

            Assert.Contains(result.Report.Findings, finding => finding.Code == "audit.robots.soft-404" && finding.Severity == SeoSeverity.Warning);
            Assert.Contains(result.Report.Findings, finding => finding.Code == "audit.sitemap.soft-404" && finding.Severity == SeoSeverity.Warning);
            Assert.Contains(result.Report.Findings, finding => finding.Code == "audit.llms.soft-404" && finding.Severity == SeoSeverity.Info);
            Assert.Contains(result.Report.Findings, finding => finding.Code == "audit.llms-json.soft-404" && finding.Severity == SeoSeverity.Info);
            Assert.DoesNotContain(result.Report.Findings, finding => finding.Code == "audit.robots.missing");
            Assert.DoesNotContain(result.Report.Findings, finding => finding.Code == "robots.ai-policy.missing");
            Assert.DoesNotContain(result.Report.Findings, finding => finding.Code == "sitemap.root.invalid");
            Assert.DoesNotContain(result.Report.Findings, finding => finding.Code == "llms.title.missing");
            Assert.DoesNotContain(result.Report.Findings, finding => finding.Code == "llms.json.invalid");
        }

        /// <summary>A relative URL is rejected before any request is made.</summary>
        [Fact]
        public async Task RelativeUrlIsRejected()
        {
            await Assert.ThrowsAsync<ArgumentException>(() => SeoAudit.CheckAsync("/pricing", new HttpClient(new StubHandler())));
        }

        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly Dictionary<string, StubAnswer> _answers = new Dictionary<string, StubAnswer>(StringComparer.Ordinal);

            internal StubHandler Add(string url, string body, string contentType, string? vary = null, string? accept = null, string? xRobotsTag = null)
            {
                _answers[accept is null ? url : url + " " + accept] = new StubAnswer(body, contentType, vary, xRobotsTag);
                return this;
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                string key = request.RequestUri is null ? string.Empty : request.RequestUri.ToString();
                string? accept = request.Headers.Accept.Count > 0 ? request.Headers.Accept.ToString() : null;
                StubAnswer? answer;
                if (accept is not null && _answers.TryGetValue(key + " " + accept, out StubAnswer? negotiated))
                {
                    answer = negotiated;
                }
                else
                {
                    _answers.TryGetValue(key, out answer);
                }
                if (answer is null)
                {
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
                }
                HttpResponseMessage response = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(answer.Body, Encoding.UTF8, answer.ContentType),
                };
                if (answer.Vary is not null)
                {
                    response.Headers.TryAddWithoutValidation("Vary", answer.Vary);
                }
                if (answer.XRobotsTag is not null)
                {
                    response.Headers.TryAddWithoutValidation("X-Robots-Tag", answer.XRobotsTag);
                }
                return Task.FromResult(response);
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
    }
}
