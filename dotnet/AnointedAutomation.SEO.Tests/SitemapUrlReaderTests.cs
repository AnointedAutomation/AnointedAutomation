// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.SEO.Crawling;
using Xunit;

namespace AnointedAutomation.SEO.Tests
{
    public class SitemapUrlReaderTests
    {
        private const string Urlset = "<?xml version=\"1.0\" encoding=\"UTF-8\"?><urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">"
            + "<url><loc> https://example.com/one </loc></url>"
            + "<url><loc>https://example.com/two</loc></url>"
            + "<url><loc>https://example.com/one</loc></url>"
            + "</urlset>";

        /// <summary>Proves the reader keeps document order, trims each value and drops a duplicate after its first place.</summary>
        [Fact]
        public void ReadUrls_DocumentOrder()
        {
            IReadOnlyList<string> urls = SitemapUrlReader.ReadUrls(Urlset);

            Assert.Equal(new[] { "https://example.com/one", "https://example.com/two" }, urls);
        }

        /// <summary>Proves a sitemap index returns its child sitemap URLs instead of page URLs.</summary>
        [Fact]
        public void ReadUrls_SitemapIndex_ReturnsChildSitemaps()
        {
            string xml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?><sitemapindex xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">"
                + "<sitemap><loc>https://example.com/sitemap-1.xml</loc></sitemap>"
                + "<sitemap><loc>https://example.com/sitemap-2.xml</loc></sitemap>"
                + "</sitemapindex>";

            IReadOnlyList<string> urls = SitemapUrlReader.ReadUrls(xml);

            Assert.Equal(new[] { "https://example.com/sitemap-1.xml", "https://example.com/sitemap-2.xml" }, urls);
        }

        /// <summary>Proves a malformed document is refused with the line and position instead of being read as empty.</summary>
        [Fact]
        public void ReadUrls_Malformed_ThrowsFormatException()
        {
            FormatException failure = Assert.Throws<FormatException>(
                () => SitemapUrlReader.ReadUrls("<urlset><url><loc>https://example.com/one</loc></url>"));

            Assert.Contains("line", failure.Message);
            Assert.Contains("position", failure.Message);
        }
    }
}
