// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Schema;
using AnointedAutomation.SEO;
using AnointedAutomation.SEO.Sitemaps;
using Xunit;

namespace AnointedAutomation.SEO.Tests
{
    /// <summary>Covers the sitemap builder of issue #692.</summary>
    public sealed class SitemapTests
    {
        /// <summary>The document follows the sitemaps.org urlset shape and escapes text.</summary>
        [Fact]
        public void BuildRendersUrlSetWithEscapedText()
        {
            SitemapBuilder builder = new SitemapBuilder();
            builder.Add(new SitemapUrl("https://shop.example/lamp?a=1&b=2", new DateTimeOffset(2026, 12, 5, 9, 30, 0, TimeSpan.Zero))
            {
                changeFrequency = ChangeFrequency.Daily,
                priority = 0.8
            });

            string xml = Assert.Single(builder.Build());

            Assert.StartsWith("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n", xml, StringComparison.Ordinal);
            Assert.Contains("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\"", xml, StringComparison.Ordinal);
            Assert.Contains("xmlns:image=\"http://www.google.com/schemas/sitemap-image/1.1\"", xml, StringComparison.Ordinal);
            Assert.Contains("xmlns:video=\"http://www.google.com/schemas/sitemap-video/1.1\"", xml, StringComparison.Ordinal);
            Assert.Contains("xmlns:news=\"http://www.google.com/schemas/sitemap-news/0.9\"", xml, StringComparison.Ordinal);
            Assert.Contains("xmlns:xhtml=\"http://www.w3.org/1999/xhtml\"", xml, StringComparison.Ordinal);
            Assert.Contains("<loc>https://shop.example/lamp?a=1&amp;b=2</loc>", xml, StringComparison.Ordinal);
            Assert.Contains("<lastmod>2026-12-05T09:30:00Z</lastmod>", xml, StringComparison.Ordinal);
            Assert.Contains("<changefreq>daily</changefreq>", xml, StringComparison.Ordinal);
            Assert.Contains("<priority>0.8</priority>", xml, StringComparison.Ordinal);
            Assert.EndsWith("</urlset>\n", xml, StringComparison.Ordinal);
        }

        /// <summary>Image, video, news and hreflang extensions use their own namespaces.</summary>
        [Fact]
        public void BuildRendersImageVideoNewsAndAlternates()
        {
            SitemapUrl url = new SitemapUrl("https://news.example/story");
            url.Images.Add(new SitemapImage("https://news.example/story.jpg") { Title = "Story photo" });
            url.Videos.Add(new SitemapVideo("https://news.example/story-thumb.jpg", "Story", "A story about the shop.")
            {
                ContentLoc = "https://cdn.example/story.mp4",
                durationSeconds = 120,
                publicationDate = new DateTimeOffset(2026, 12, 5, 8, 0, 0, TimeSpan.Zero)
            });
            url.News = new SitemapNews("Anointed News", "en", new DateTimeOffset(2026, 12, 5, 8, 0, 0, TimeSpan.Zero), "The shop opens");
            url.Alternates.Add(new SitemapAlternate("es-MX", "https://news.example/es/story"));

            SitemapBuilder builder = new SitemapBuilder();
            builder.Add(url);

            string xml = Assert.Single(builder.Build());

            Assert.Contains("<image:loc>https://news.example/story.jpg</image:loc>", xml, StringComparison.Ordinal);
            Assert.Contains("<image:title>Story photo</image:title>", xml, StringComparison.Ordinal);
            Assert.Contains("<video:content_loc>https://cdn.example/story.mp4</video:content_loc>", xml, StringComparison.Ordinal);
            Assert.Contains("<video:duration>120</video:duration>", xml, StringComparison.Ordinal);
            Assert.Contains("<video:publication_date>2026-12-05T08:00:00Z</video:publication_date>", xml, StringComparison.Ordinal);
            Assert.Contains("<news:name>Anointed News</news:name>", xml, StringComparison.Ordinal);
            Assert.Contains("<news:language>en</news:language>", xml, StringComparison.Ordinal);
            Assert.Contains("<news:title>The shop opens</news:title>", xml, StringComparison.Ordinal);
            Assert.Contains("<xhtml:link rel=\"alternate\" hreflang=\"es-MX\" href=\"https://news.example/es/story\" />", xml, StringComparison.Ordinal);
        }

        /// <summary>The builder splits at a small URL budget, and every entry lands in exactly one document.</summary>
        [Fact]
        public void BuildSplitsAtTheUrlBudget()
        {
            SitemapBuilder builder = new SitemapBuilder(maxUrlsPerSitemap: 2);
            for (int i = 0; i < 5; i++)
            {
                builder.Add(new SitemapUrl("https://shop.example/page-" + i.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            }

            IReadOnlyList<string> documents = builder.Build();

            Assert.Equal(3, documents.Count);
            Assert.Equal(2, CountOccurrences(documents[0], "<url>"));
            Assert.Equal(2, CountOccurrences(documents[1], "<url>"));
            Assert.Equal(1, CountOccurrences(documents[2], "<url>"));
            for (int i = 0; i < documents.Count; i++)
            {
                Assert.StartsWith("<?xml version=", documents[i], StringComparison.Ordinal);
                Assert.EndsWith("</urlset>\n", documents[i], StringComparison.Ordinal);
            }
        }

        /// <summary>The builder also splits at a small byte budget, even when the URL count is under the limit.</summary>
        [Fact]
        public void BuildSplitsAtTheByteBudget()
        {
            string longSegment = new string('a', 200);
            SitemapBuilder builder = new SitemapBuilder(maxUrlsPerSitemap: 50000, maxBytesPerSitemap: 700);
            for (int i = 0; i < 4; i++)
            {
                builder.Add(new SitemapUrl("https://shop.example/" + longSegment + "-" + i.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            }

            IReadOnlyList<string> documents = builder.Build();

            Assert.True(documents.Count > 1, "A 700 byte budget cannot hold four 200 character URLs.");
            int total = 0;
            for (int i = 0; i < documents.Count; i++)
            {
                total += CountOccurrences(documents[i], "<url>");
            }
            Assert.Equal(4, total);
        }

        /// <summary>Gzipped documents round-trip to the plain ones.</summary>
        [Fact]
        public void GzippedDocumentsRoundTrip()
        {
            SitemapBuilder builder = new SitemapBuilder();
            builder.Add(new SitemapUrl("https://shop.example/one"));
            builder.Add(new SitemapUrl("https://shop.example/two"));

            IReadOnlyList<string> plain = builder.Build();
            IReadOnlyList<byte[]> gzipped = builder.BuildGzipped();

            Assert.Equal(plain.Count, gzipped.Count);
            for (int i = 0; i < plain.Count; i++)
            {
                Assert.Equal(plain[i], Unzip(gzipped[i]));
            }
        }

        /// <summary>A relative loc, a bad priority and a missing video source are errors, so Build refuses the sitemap.</summary>
        [Fact]
        public void ValidateReportsAbsolutePriorityAndVideoProblems()
        {
            SitemapUrl relative = new SitemapUrl("/relative-page");
            SitemapUrl badPriority = new SitemapUrl("https://shop.example/priority") { priority = 1.5 };
            SitemapUrl badVideo = new SitemapUrl("https://shop.example/video");
            badVideo.Videos.Add(new SitemapVideo("https://shop.example/thumb.jpg", "Video", "A video without a source."));

            SitemapBuilder builder = new SitemapBuilder();
            builder.Add(relative);
            builder.Add(badPriority);
            builder.Add(badVideo);

            SeoReport report = builder.Validate();

            Assert.False(report.Passed);
            Assert.Contains(report.Findings, finding => finding.Code == "sitemap.url.not_absolute");
            Assert.Contains(report.Findings, finding => finding.Code == "sitemap.priority.range");
            Assert.Contains(report.Findings, finding => finding.Code == "sitemap.video.source");
            Assert.Throws<InvalidOperationException>(() => builder.Build());
        }

        /// <summary>An empty sitemap still renders one document, with a warning.</summary>
        [Fact]
        public void EmptySitemapRendersOneDocumentWithAWarning()
        {
            SitemapBuilder builder = new SitemapBuilder();

            SeoReport report = builder.Validate();
            string xml = Assert.Single(builder.Build());

            Assert.Contains(report.Findings, finding => finding.Code == "sitemap.empty" && finding.Severity == SeoSeverity.Warning);
            Assert.Contains("<urlset", xml, StringComparison.Ordinal);
        }

        /// <summary>Every enabled agent resource is listed automatically, including Markdown page versions and feeds.</summary>
        [Fact]
        public void AgentResourcesAreAddedAutomatically()
        {
            SitemapAgentResources resources = new SitemapAgentResources("https://shop.example");
            resources.MarkdownPages.Add("/pricing");
            resources.Feeds.Add("https://cdn.example/products.jsonl");
            resources.McpUrl = "https://shop.example/mcp";
            resources.ApiDocsUrl = "https://shop.example/docs/api";
            resources.lastModified = new DateTimeOffset(2026, 12, 5, 9, 30, 0, TimeSpan.Zero);

            SitemapBuilder builder = new SitemapBuilder();
            builder.Add(new SitemapUrl("https://shop.example/"));
            builder.AddAgentResources(resources);
            string xml = Assert.Single(builder.Build());

            Assert.Contains("<loc>https://shop.example/llms.txt</loc>", xml, StringComparison.Ordinal);
            Assert.Contains("<loc>https://shop.example/llms-full.txt</loc>", xml, StringComparison.Ordinal);
            Assert.Contains("<loc>https://shop.example/llms.json</loc>", xml, StringComparison.Ordinal);
            Assert.Contains("<loc>https://shop.example/pricing.md</loc>", xml, StringComparison.Ordinal);
            Assert.Contains("<loc>https://cdn.example/products.jsonl</loc>", xml, StringComparison.Ordinal);
            Assert.Contains("<loc>https://shop.example/mcp</loc>", xml, StringComparison.Ordinal);
            Assert.Contains("<loc>https://shop.example/docs/api</loc>", xml, StringComparison.Ordinal);
            Assert.Contains("<lastmod>2026-12-05T09:30:00Z</lastmod>", xml, StringComparison.Ordinal);
        }

        /// <summary>A split set builds its sitemap index automatically, and one document needs no index.</summary>
        [Fact]
        public void BuildSiteBuildsTheIndexOnlyWhenThereAreSeveralDocuments()
        {
            SitemapBuilder builder = new SitemapBuilder(maxUrlsPerSitemap: 2);
            for (int i = 0; i < 3; i++)
            {
                builder.Add(new SitemapUrl("https://shop.example/page-" + i.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            }

            SitemapSet set = builder.BuildSite(index => "https://shop.example/sitemap-" + (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + ".xml", new DateTimeOffset(2026, 12, 5, 9, 30, 0, TimeSpan.Zero));

            Assert.Equal(2, set.Documents.Count);
            Assert.NotNull(set.Index);
            Assert.Contains("<loc>https://shop.example/sitemap-1.xml</loc>", set.Index, StringComparison.Ordinal);
            Assert.Contains("<loc>https://shop.example/sitemap-2.xml</loc>", set.Index, StringComparison.Ordinal);

            SitemapBuilder single = new SitemapBuilder();
            single.Add(new SitemapUrl("https://shop.example/one"));
            SitemapSet one = single.BuildSite(index => "https://shop.example/sitemap-" + (index + 1) + ".xml");
            Assert.Single(one.Documents);
            Assert.Null(one.Index);
        }

        /// <summary>A news sitemap enforces 1,000 URLs and the 48-hour window.</summary>
        [Fact]
        public void NewsSitemapEnforcesItsLimits()
        {
            DateTimeOffset now = new DateTimeOffset(2026, 12, 5, 9, 30, 0, TimeSpan.Zero);
            SitemapBuilder builder = new SitemapBuilder(maxUrlsPerSitemap: 50000);
            for (int i = 0; i < 1001; i++)
            {
                SitemapUrl url = new SitemapUrl("https://news.example/story-" + i.ToString(System.Globalization.CultureInfo.InvariantCulture));
                url.News = new SitemapNews("Anointed News", "en", now.AddHours(-1), "Story " + i);
                builder.Add(url);
            }
            SitemapUrl stale = new SitemapUrl("https://news.example/old");
            stale.News = new SitemapNews("Anointed News", "en", now.AddHours(-49), "Old story");
            builder.Add(stale);

            SeoReport report = builder.Validate(now);

            Assert.Contains(report.Findings, finding => finding.Code == "sitemap.news.tooMany" && finding.Severity == SeoSeverity.Error);
            Assert.Contains(report.Findings, finding => finding.Code == "sitemap.news.stale" && finding.Severity == SeoSeverity.Warning);
        }

        /// <summary>The default 50,000 URL budget is the protocol limit and is tested at the real boundary.</summary>
        [Fact]
        public void SplitsAtTheReal50000UrlLimit()
        {
            SitemapBuilder builder = new SitemapBuilder();
            for (int i = 0; i < 50001; i++)
            {
                builder.Add(new SitemapUrl("https://shop.example/page-" + i.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            }

            IReadOnlyList<string> documents = builder.Build();

            Assert.Equal(2, documents.Count);
            Assert.Equal(50000, CountOccurrences(documents[0], "<url>"));
            Assert.Equal(1, CountOccurrences(documents[1], "<url>"));
        }

        /// <summary>A core sitemap validates against the sitemaps.org 0.9 XSD.</summary>
        [Fact]
        public void CoreSitemapValidatesAgainstTheSitemapsOrgXsd()
        {
            SitemapBuilder builder = new SitemapBuilder();
            builder.Add(new SitemapUrl("https://shop.example/", new DateTimeOffset(2026, 12, 5, 9, 30, 0, TimeSpan.Zero)) { priority = 1.0 });
            builder.Add(new SitemapUrl("https://shop.example/about") { changeFrequency = ChangeFrequency.Monthly });
            string xml = Assert.Single(builder.Build());

            XmlSchemaSet schemas = new XmlSchemaSet();
            schemas.Add("http://www.sitemaps.org/schemas/sitemap/0.9", Path.Combine(System.AppContext.BaseDirectory, "TestData", "sitemap-0.9.xsd"));
            XmlReaderSettings settings = new XmlReaderSettings
            {
                ValidationType = ValidationType.Schema,
                Schemas = schemas
            };
            using (StringReader text = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(text, settings))
            {
                while (reader.Read())
                {
                }
            }
        }

        /// <summary>The sitemap index points at the documents, and a relative location is rejected.</summary>
        [Fact]
        public void SitemapIndexRendersLocations()
        {
            string xml = SitemapIndex.Build(
                new string[] { "https://shop.example/sitemap-1.xml", "https://shop.example/sitemap-2.xml" },
                new DateTimeOffset(2026, 12, 5, 9, 30, 0, TimeSpan.Zero));

            Assert.StartsWith("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n", xml, StringComparison.Ordinal);
            Assert.Contains("<sitemapindex xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">", xml, StringComparison.Ordinal);
            Assert.Contains("<loc>https://shop.example/sitemap-1.xml</loc>", xml, StringComparison.Ordinal);
            Assert.Contains("<loc>https://shop.example/sitemap-2.xml</loc>", xml, StringComparison.Ordinal);
            Assert.Contains("<lastmod>2026-12-05T09:30:00Z</lastmod>", xml, StringComparison.Ordinal);
            Assert.EndsWith("</sitemapindex>\n", xml, StringComparison.Ordinal);
            Assert.Throws<ArgumentException>(() => SitemapIndex.Build(new string[] { "/sitemap-1.xml" }));
            Assert.Throws<ArgumentException>(() => SitemapIndex.Build(Array.Empty<string>()));
        }

        /// <summary>The entries reject missing required values and the builder rejects a bad budget.</summary>
        [Fact]
        public void ModelsRejectBadInput()
        {
            Assert.Throws<ArgumentException>(() => new SitemapUrl(" "));
            Assert.Throws<ArgumentException>(() => new SitemapImage(""));
            Assert.Throws<ArgumentException>(() => new SitemapVideo("https://shop.example/a.jpg", "", "Description"));
            Assert.Throws<ArgumentException>(() => new SitemapNews("", "en", DateTimeOffset.UtcNow, "Title"));
            Assert.Throws<ArgumentException>(() => new SitemapAlternate("es", ""));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SitemapBuilder(maxUrlsPerSitemap: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SitemapBuilder(maxBytesPerSitemap: 10));
            Assert.Throws<ArgumentNullException>(() => new SitemapBuilder().Add(null!));
        }

        /// <summary>Text is escaped for both element content and attribute values.</summary>
        [Fact]
        public void EscapeHandlesEveryXmlCharacter()
        {
            Assert.Equal("a &amp; b &lt;c&gt; &quot;d&quot; &apos;e&apos;", SitemapBuilder.Escape("a & b <c> \"d\" 'e'"));
            Assert.Equal("", SitemapBuilder.Escape(null));
        }

        private static string Unzip(byte[] bytes)
        {
            using (GZipStream gzip = new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress))
            using (StreamReader reader = new StreamReader(gzip, Encoding.UTF8))
            {
                return reader.ReadToEnd();
            }
        }

        private static int CountOccurrences(string text, string value)
        {
            int count = 0;
            int index = 0;
            while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += value.Length;
            }
            return count;
        }
    }
}
