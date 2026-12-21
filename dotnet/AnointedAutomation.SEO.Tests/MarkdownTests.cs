// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.SEO.Markdown;
using Xunit;

namespace AnointedAutomation.SEO.Tests
{
    /// <summary>Covers Markdown for agents and content negotiation of issue #699.</summary>
    public sealed class MarkdownTests
    {
        private const string Page =
            "<!doctype html><html><head><title>Pricing</title>" +
            "<script type=\"application/ld+json\">{\"@type\":\"Product\",\"name\":\"Lamp\"}</script>" +
            "<style>.x{color:red}</style></head><body>" +
            "<header><nav><a href=\"/\">Home</a></nav></header>" +
            "<main><h1>Simple pricing</h1><p>One plan, <strong>no surprises</strong>.</p>" +
            "<h2>Included</h2><ul><li>Hosting</li><li>Support</li></ul>" +
            "<table><tr><th>Plan</th><th>Price</th></tr><tr><td>Pro</td><td>$10</td></tr></table>" +
            "<p>Read the <a href=\"https://example.com/docs\">docs</a>.</p></main>" +
            "<footer>Built by us</footer><script>alert('x')</script></body></html>";

        /// <summary>An explicit Markdown preference wins; a bare wildcard does not.</summary>
        [Fact]
        public void AcceptsMarkdownRespectsQValues()
        {
            Assert.True(MarkdownNegotiation.AcceptsMarkdown("text/markdown"));
            Assert.True(MarkdownNegotiation.AcceptsMarkdown("text/markdown, text/html;q=0.5"));
            Assert.True(MarkdownNegotiation.AcceptsMarkdown("text/html;q=0.2, text/markdown;q=0.9"));
            Assert.False(MarkdownNegotiation.AcceptsMarkdown("text/html, text/markdown;q=0.9"));
            Assert.False(MarkdownNegotiation.AcceptsMarkdown("text/html"));
            Assert.False(MarkdownNegotiation.AcceptsMarkdown("*/*"));
            Assert.False(MarkdownNegotiation.AcceptsMarkdown(null));
            Assert.False(MarkdownNegotiation.AcceptsMarkdown(string.Empty));
        }

        /// <summary>Null or blank HTML converts to an empty document.</summary>
        [Fact]
        public void BlankHtmlConvertsToEmpty()
        {
            Assert.Equal(string.Empty, HtmlMarkdownConverter.ToMarkdown(null));
            Assert.Equal(string.Empty, HtmlMarkdownConverter.ToMarkdown("   "));
        }

        /// <summary>Chrome is dropped while headings, lists, links and tables survive.</summary>
        [Fact]
        public void ConvertsContentAndDropsChrome()
        {
            string markdown = HtmlMarkdownConverter.ToMarkdown(Page);

            Assert.Contains("# Simple pricing", markdown, StringComparison.Ordinal);
            Assert.Contains("**no surprises**", markdown, StringComparison.Ordinal);
            Assert.Contains("- Hosting", markdown, StringComparison.Ordinal);
            Assert.Contains("[docs](https://example.com/docs)", markdown, StringComparison.Ordinal);
            Assert.Contains("| Plan | Price |", markdown, StringComparison.Ordinal);
            Assert.Contains("| --- | --- |", markdown, StringComparison.Ordinal);
            Assert.Contains("| Pro | $10 |", markdown, StringComparison.Ordinal);
            Assert.DoesNotContain("Home", markdown, StringComparison.Ordinal);
            Assert.DoesNotContain("Built by us", markdown, StringComparison.Ordinal);
            Assert.DoesNotContain("alert", markdown, StringComparison.Ordinal);
        }

        /// <summary>JSON-LD is kept as structured facts at the end of the document.</summary>
        [Fact]
        public void KeepsJsonLdFacts()
        {
            string markdown = HtmlMarkdownConverter.ToMarkdown(Page);

            Assert.Contains("## Structured data", markdown, StringComparison.Ordinal);
            Assert.Contains("```json", markdown, StringComparison.Ordinal);
            Assert.Contains("\"@type\":\"Product\"", markdown, StringComparison.Ordinal);
        }

        /// <summary>A missing .md page answers 404 instead of falling back to HTML.</summary>
        [Fact]
        public void MissingMarkdownPageIsNotFound()
        {
            MarkdownRequest request = new MarkdownRequest("GET", "/missing.md", null, path => null);

            MarkdownResponse response = MarkdownNegotiation.Handle(request);

            Assert.True(response.handled);
            Assert.Equal(404, response.statusCode);
        }

        /// <summary>Paths are normalized before the provider sees them.</summary>
        [Fact]
        public void NormalizesPaths()
        {
            Assert.Equal("/", MarkdownNegotiation.NormalizePath(""));
            Assert.Equal("/pricing", MarkdownNegotiation.NormalizePath("pricing?x=1"));
            Assert.Equal("/pricing.md", MarkdownNegotiation.NormalizePath("/pricing.md#top"));
        }

        /// <summary>Without a Markdown preference the HTML pipeline continues.</summary>
        [Fact]
        public void PassesThroughHtmlByDefault()
        {
            MarkdownRequest request = new MarkdownRequest("GET", "/pricing", "text/html", path => Page);

            MarkdownResponse response = MarkdownNegotiation.Handle(request);

            Assert.False(response.handled);
            Assert.Equal(string.Empty, response.Body);
            Assert.Equal("Accept", MarkdownResponse.Vary);
        }

        /// <summary>Only GET and HEAD are served.</summary>
        [Fact]
        public void RejectsOtherMethods()
        {
            MarkdownRequest request = new MarkdownRequest("POST", "/pricing", "text/markdown", path => Page);

            MarkdownResponse response = MarkdownNegotiation.Handle(request);

            Assert.True(response.handled);
            Assert.Equal(405, response.statusCode);
        }

        /// <summary>The .md URL serves Markdown for the page without the suffix, ignoring the query string.</summary>
        [Fact]
        public void ServesDotMdPath()
        {
            string? requested = null;
            MarkdownRequest request = new MarkdownRequest("GET", "/pricing.md?ref=agent", null, path =>
            {
                requested = path;
                return Page;
            });

            MarkdownResponse response = MarkdownNegotiation.Handle(request);

            Assert.Equal("/pricing", requested);
            Assert.True(response.handled);
            Assert.Equal(200, response.statusCode);
            Assert.Contains("# Simple pricing", response.Body, StringComparison.Ordinal);
        }

        /// <summary>An Accept: text/markdown request is served as Markdown with Vary: Accept.</summary>
        [Fact]
        public void ServesMarkdownForAccept()
        {
            MarkdownRequest request = new MarkdownRequest("GET", "/pricing", "text/markdown", path => string.Equals(path, "/pricing", StringComparison.Ordinal) ? Page : null);

            MarkdownResponse response = MarkdownNegotiation.Handle(request);

            Assert.True(response.handled);
            Assert.Equal(200, response.statusCode);
            Assert.Equal(MarkdownNegotiation.MarkdownContentType, response.ContentType);
            Assert.Equal("Accept", MarkdownResponse.Vary);
            Assert.Contains("# Simple pricing", response.Body, StringComparison.Ordinal);
        }
    }
}
