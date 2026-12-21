// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace AnointedAutomation.SEO.Sitemaps
{
    /// <summary>
    /// Builds sitemaps.org XML from a page list. Output follows the protocol: the urlset namespaces, UTF-8 XML
    /// declaration, escaped text, ISO 8601 lastmod and a priority between 0.0 and 1.0. Documents are split into a
    /// sitemap index at the configured URL count (50,000 by default) or byte size (50 MB by default), so a test can
    /// use a small budget.
    /// </summary>
    public sealed class SitemapBuilder
    {

        /// <summary>The news sitemap extension allows at most 1,000 URLs in one sitemap.</summary>
        public const int NewsMaxUrls = 1000;

        /// <summary>The sitemaps.org protocol limit of uncompressed bytes in one sitemap document: 50 MB (52,428,800).</summary>
        public const int ProtocolMaxBytes = 52428800;

        /// <summary>The sitemaps.org protocol limit of URLs in one sitemap document: 50,000.</summary>
        public const int ProtocolMaxUrls = 50000;

        private const string UrlSetClose = "</urlset>\n";
        private const string UrlSetOpen =
            "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n"
            + "<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\"\n"
            + "        xmlns:image=\"http://www.google.com/schemas/sitemap-image/1.1\"\n"
            + "        xmlns:video=\"http://www.google.com/schemas/sitemap-video/1.1\"\n"
            + "        xmlns:news=\"http://www.google.com/schemas/sitemap-news/0.9\"\n"
            + "        xmlns:xhtml=\"http://www.w3.org/1999/xhtml\">\n";

        /// <summary>The news sitemap extension covers articles published in the last 48 hours.</summary>
        public static readonly TimeSpan NewsWindow = TimeSpan.FromHours(48);

        private readonly List<SitemapUrl> _urls = new List<SitemapUrl>();

        /// <summary>Creates a builder.</summary>
        /// <param name="maxUrlsPerSitemap">Maximum entries in one document. Defaults to 50,000 (the protocol limit).</param>
        /// <param name="maxBytesPerSitemap">Maximum uncompressed bytes in one document. Defaults to 50 MB (the protocol limit).</param>
        /// <exception cref="ArgumentOutOfRangeException">A budget is not positive.</exception>
        public SitemapBuilder(int maxUrlsPerSitemap = ProtocolMaxUrls, long maxBytesPerSitemap = ProtocolMaxBytes)
        {
            if (maxUrlsPerSitemap < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxUrlsPerSitemap), "A sitemap needs at least one URL slot.");
            }
            if (maxBytesPerSitemap < 128)
            {
                throw new ArgumentOutOfRangeException(nameof(maxBytesPerSitemap), "A sitemap needs a positive byte budget.");
            }
            this.maxUrlsPerSitemap = maxUrlsPerSitemap;
            this.maxBytesPerSitemap = maxBytesPerSitemap;
        }

        /// <summary>Number of entries added so far.</summary>
        public int Count { get { return _urls.Count; } }

        /// <summary>Maximum uncompressed bytes in one document.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public long maxBytesPerSitemap { get; }

        /// <summary>Maximum entries in one document.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int maxUrlsPerSitemap { get; }

        /// <summary>Adds one entry.</summary>
        /// <param name="url">The entry. Not null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="url"/> is null.</exception>
        public void Add(SitemapUrl url)
        {
            if (url == null)
            {
                throw new ArgumentNullException(nameof(url));
            }
            _urls.Add(url);
        }

        /// <summary>
        /// Adds every enabled agent-facing resource (llms files, Markdown page versions, product feeds, MCP and API docs).
        /// </summary>
        /// <param name="resources">The site's agent resources. Not null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="resources"/> is null.</exception>
        public void AddAgentResources(SitemapAgentResources resources)
        {
            if (resources == null)
            {
                throw new ArgumentNullException(nameof(resources));
            }
            IReadOnlyList<string> urls = resources.Urls();
            for (int i = 0; i < urls.Count; i++)
            {
                Add(new SitemapUrl(urls[i], resources.lastModified));
            }
        }

        /// <summary>
        /// Renders one or more urlset documents, splitting at <see cref="maxUrlsPerSitemap"/> or
        /// <see cref="maxBytesPerSitemap"/>. A single entry larger than the byte budget still gets its own document.
        /// </summary>
        /// <returns>The documents, in order.</returns>
        /// <exception cref="InvalidOperationException">An entry has an error finding.</exception>
        public IReadOnlyList<string> Build()
        {
            SeoReport report = Validate();
            if (!report.Passed)
            {
                throw new InvalidOperationException("The sitemap has validation errors: " + report.Findings[0].ToString());
            }

            List<string> documents = new List<string>();
            StringBuilder current = new StringBuilder();
            int currentCount = 0;
            long envelopeBytes = Encoding.UTF8.GetByteCount(UrlSetOpen) + Encoding.UTF8.GetByteCount(UrlSetClose);
            long currentBytes = envelopeBytes;

            for (int i = 0; i < _urls.Count; i++)
            {
                string entry = RenderEntry(_urls[i]);
                long entryBytes = Encoding.UTF8.GetByteCount(entry);

                if (currentCount > 0 && (currentCount + 1 > maxUrlsPerSitemap || currentBytes + entryBytes > maxBytesPerSitemap))
                {
                    documents.Add(UrlSetOpen + current.ToString() + UrlSetClose);
                    current.Clear();
                    currentCount = 0;
                    currentBytes = envelopeBytes;
                }

                current.Append(entry);
                currentCount++;
                currentBytes += entryBytes;
            }

            documents.Add(UrlSetOpen + current.ToString() + UrlSetClose);
            return documents;
        }

        /// <summary>Renders the same documents as <see cref="Build"/> and gzips each one.</summary>
        /// <returns>The gzipped documents, in order.</returns>
        public IReadOnlyList<byte[]> BuildGzipped()
        {
            IReadOnlyList<string> documents = Build();
            List<byte[]> gzipped = new List<byte[]>(documents.Count);
            for (int i = 0; i < documents.Count; i++)
            {
                gzipped.Add(Gzip(documents[i]));
            }
            return gzipped;
        }

        /// <summary>
        /// Renders the documents and, when the set needs more than one, a sitemap index that points at them. The caller
        /// names each document (for example <c>i =&gt; "https://example.com/sitemap-" + (i + 1) + ".xml"</c>), so the
        /// index is ready to serve.
        /// </summary>
        /// <param name="documentUrl">Absolute URL for the document at a zero-based index.</param>
        /// <param name="lastModified">When the set last changed, when known.</param>
        /// <returns>The documents, their locations and the index (null for a single document).</returns>
        /// <exception cref="ArgumentNullException"><paramref name="documentUrl"/> is null.</exception>
        /// <exception cref="ArgumentException">A produced location is not absolute.</exception>
        public SitemapSet BuildSite(Func<int, string> documentUrl, DateTimeOffset? lastModified = null)
        {
            if (documentUrl == null)
            {
                throw new ArgumentNullException(nameof(documentUrl));
            }
            IReadOnlyList<string> documents = Build();
            List<string> locations = new List<string>(documents.Count);
            for (int i = 0; i < documents.Count; i++)
            {
                string location = documentUrl(i);
                if (!Uri.TryCreate(location, UriKind.Absolute, out Uri? uri)
                    || (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) && !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal)))
                {
                    throw new ArgumentException("A sitemap document location must be an absolute http or https URL.", nameof(documentUrl));
                }
                locations.Add(location);
            }
            string? index = documents.Count > 1 ? SitemapIndex.Build(locations, lastModified) : null;
            return new SitemapSet(documents, locations, index);
        }

        /// <summary>Escapes text for XML element content and attribute values.</summary>
        /// <param name="value">The text to escape. Null becomes empty.</param>
        /// <returns>The escaped text.</returns>
        public static string Escape(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }
            StringBuilder builder = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                char character = value[i];
                switch (character)
                {
                    case '&':
                        builder.Append("&amp;");
                        break;
                    case '<':
                        builder.Append("&lt;");
                        break;
                    case '>':
                        builder.Append("&gt;");
                        break;
                    case '"':
                        builder.Append("&quot;");
                        break;
                    case '\'':
                        builder.Append("&apos;");
                        break;
                    default:
                        builder.Append(character);
                        break;
                }
            }
            return builder.ToString();
        }

        /// <summary>Gzips one UTF-8 document.</summary>
        /// <param name="content">The document text.</param>
        /// <returns>The gzipped bytes.</returns>
        public static byte[] Gzip(string content)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }
            using (MemoryStream output = new MemoryStream())
            {
                using (GZipStream gzip = new GZipStream(output, CompressionLevel.SmallestSize, leaveOpen: true))
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(content);
                    gzip.Write(bytes, 0, bytes.Length);
                }
                return output.ToArray();
            }
        }

        /// <summary>Renders an ISO 8601 UTC date-time for lastmod.</summary>
        /// <param name="value">The date-time to render.</param>
        /// <returns>The ISO 8601 form, for example <c>2026-12-05T09:30:00Z</c>.</returns>
        public static string IsoDate(DateTimeOffset value)
        {
            return value.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Checks every entry and returns the findings: a relative or non-http loc, a duplicated loc, a priority outside
        /// 0.0-1.0, a relative image, video, alternate or license URL, an empty sitemap, and the news extension limits
        /// (1,000 URLs and 48 hours).
        /// </summary>
        /// <returns>The findings as a report.</returns>
        public SeoReport Validate()
        {
            return Validate(DateTimeOffset.UtcNow);
        }

        /// <summary>
        /// Checks every entry as <see cref="Validate()"/> does, using <paramref name="now"/> for the news window.
        /// </summary>
        /// <param name="now">The current time, for the 48-hour news window.</param>
        /// <returns>The findings as a report.</returns>
        public SeoReport Validate(DateTimeOffset now)
        {
            SeoReport report = new SeoReport();
            if (_urls.Count == 0)
            {
                report.Add(new SeoFinding("sitemap.empty", SeoSeverity.Warning, "The sitemap has no URLs."));
            }

            int newsCount = 0;
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < _urls.Count; i++)
            {
                SitemapUrl url = _urls[i];
                ValidateLoc(report, url, seen);
                ValidateNews(report, url, now, ref newsCount);
                ValidateImages(report, url);
                ValidateVideos(report, url);
                ValidateAlternates(report, url);
            }

            if (newsCount > NewsMaxUrls)
            {
                report.Add(new SeoFinding("sitemap.news.tooMany", SeoSeverity.Error, "A news sitemap allows at most " + NewsMaxUrls + " URLs; this one has " + newsCount + "."));
            }

            return report;
        }

        private static void AppendOptional(StringBuilder builder, string element, string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }
            builder.Append("      <").Append(element).Append('>').Append(Escape(value)).Append("</").Append(element).Append(">\n");
        }

        private static string ChangeFrequencyToken(ChangeFrequency value)
        {
            switch (value)
            {
                case ChangeFrequency.Always:
                    return "always";
                case ChangeFrequency.Hourly:
                    return "hourly";
                case ChangeFrequency.Daily:
                    return "daily";
                case ChangeFrequency.Weekly:
                    return "weekly";
                case ChangeFrequency.Monthly:
                    return "monthly";
                case ChangeFrequency.Yearly:
                    return "yearly";
                case ChangeFrequency.Never:
                    return "never";
                default:
                    throw new ArgumentOutOfRangeException(nameof(value), "None has no token.");
            }
        }

        private static bool IsHttpUrl(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }
            return Uri.TryCreate(value, UriKind.Absolute, out Uri? uri)
                && (string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) || string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal));
        }

        private static string RenderEntry(SitemapUrl url)
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("  <url>\n");
            builder.Append("    <loc>").Append(Escape(url.Loc)).Append("</loc>\n");

            if (url.lastModified.HasValue)
            {
                builder.Append("    <lastmod>").Append(IsoDate(url.lastModified.Value)).Append("</lastmod>\n");
            }
            if (url.changeFrequency != ChangeFrequency.None)
            {
                builder.Append("    <changefreq>").Append(ChangeFrequencyToken(url.changeFrequency)).Append("</changefreq>\n");
            }
            if (url.priority.HasValue)
            {
                builder.Append("    <priority>").Append(url.priority.Value.ToString("0.0", CultureInfo.InvariantCulture)).Append("</priority>\n");
            }

            for (int i = 0; i < url.Alternates.Count; i++)
            {
                SitemapAlternate alternate = url.Alternates[i];
                builder.Append("    <xhtml:link rel=\"alternate\" hreflang=\"").Append(Escape(alternate.Hreflang)).Append("\" href=\"")
                    .Append(Escape(alternate.Href)).Append("\" />\n");
            }

            for (int i = 0; i < url.Images.Count; i++)
            {
                SitemapImage image = url.Images[i];
                builder.Append("    <image:image>\n");
                builder.Append("      <image:loc>").Append(Escape(image.Loc)).Append("</image:loc>\n");
                // The order the sitemap-image 1.1 XSD sequence requires: loc, caption, geo_location, title, license.
                AppendOptional(builder, "image:caption", image.Caption);
                AppendOptional(builder, "image:geo_location", image.GeoLocation);
                AppendOptional(builder, "image:title", image.Title);
                AppendOptional(builder, "image:license", image.License);
                builder.Append("    </image:image>\n");
            }

            for (int i = 0; i < url.Videos.Count; i++)
            {
                SitemapVideo video = url.Videos[i];
                builder.Append("    <video:video>\n");
                builder.Append("      <video:thumbnail_loc>").Append(Escape(video.ThumbnailLoc)).Append("</video:thumbnail_loc>\n");
                builder.Append("      <video:title>").Append(Escape(video.Title)).Append("</video:title>\n");
                builder.Append("      <video:description>").Append(Escape(video.Description)).Append("</video:description>\n");
                AppendOptional(builder, "video:content_loc", video.ContentLoc);
                AppendOptional(builder, "video:player_loc", video.PlayerLoc);
                if (video.durationSeconds.HasValue)
                {
                    builder.Append("      <video:duration>").Append(video.durationSeconds.Value.ToString(CultureInfo.InvariantCulture)).Append("</video:duration>\n");
                }
                if (video.publicationDate.HasValue)
                {
                    builder.Append("      <video:publication_date>").Append(IsoDate(video.publicationDate.Value)).Append("</video:publication_date>\n");
                }
                builder.Append("    </video:video>\n");
            }

            if (url.News != null)
            {
                builder.Append("    <news:news>\n");
                builder.Append("      <news:publication>\n");
                builder.Append("        <news:name>").Append(Escape(url.News.Name)).Append("</news:name>\n");
                builder.Append("        <news:language>").Append(Escape(url.News.Language)).Append("</news:language>\n");
                builder.Append("      </news:publication>\n");
                builder.Append("      <news:publication_date>").Append(IsoDate(url.News.publicationDateUtc)).Append("</news:publication_date>\n");
                builder.Append("      <news:title>").Append(Escape(url.News.Title)).Append("</news:title>\n");
                builder.Append("    </news:news>\n");
            }

            builder.Append("  </url>\n");
            return builder.ToString();
        }

        private static void ValidateAlternates(SeoReport report, SitemapUrl url)
        {
            string page = url.Loc;
            for (int alternateIndex = 0; alternateIndex < url.Alternates.Count; alternateIndex++)
            {
                SitemapAlternate alternate = url.Alternates[alternateIndex];
                if (!IsHttpUrl(alternate.Href))
                {
                    report.Add(new SeoFinding("sitemap.alternate.not_absolute", SeoSeverity.Error, "An alternate href must be an absolute http or https URL.", page));
                }
            }
        }

        private static void ValidateImages(SeoReport report, SitemapUrl url)
        {
            string page = url.Loc;
            for (int imageIndex = 0; imageIndex < url.Images.Count; imageIndex++)
            {
                SitemapImage image = url.Images[imageIndex];
                if (!IsHttpUrl(image.Loc))
                {
                    report.Add(new SeoFinding("sitemap.image.not_absolute", SeoSeverity.Error, "An image loc must be an absolute http or https URL.", page));
                }
                if (!string.IsNullOrWhiteSpace(image.License) && !IsHttpUrl(image.License))
                {
                    report.Add(new SeoFinding("sitemap.image.license", SeoSeverity.Warning, "An image license should be an absolute URL.", page));
                }
            }
        }

        private static void ValidateLoc(SeoReport report, SitemapUrl url, HashSet<string> seen)
        {
            string page = url.Loc;
            if (!IsHttpUrl(url.Loc))
            {
                report.Add(new SeoFinding("sitemap.url.not_absolute", SeoSeverity.Error, "A loc must be an absolute http or https URL.", page));
            }
            if (!seen.Add(url.Loc))
            {
                report.Add(new SeoFinding("sitemap.url.duplicate", SeoSeverity.Warning, "The same loc is listed more than once.", page));
            }
            if (url.priority.HasValue && (url.priority.Value < 0.0 || url.priority.Value > 1.0))
            {
                report.Add(new SeoFinding("sitemap.priority.range", SeoSeverity.Error, "Priority must be between 0.0 and 1.0.", page));
            }
            if (url.lastModified.HasValue && url.lastModified.Value.Year < 1900)
            {
                report.Add(new SeoFinding("sitemap.lastmod.invalid", SeoSeverity.Error, "lastmod must be a real date.", page));
            }
        }

        private static void ValidateNews(SeoReport report, SitemapUrl url, DateTimeOffset now, ref int newsCount)
        {
            if (url.News == null)
            {
                return;
            }
            newsCount++;
            if (now - url.News.publicationDateUtc > NewsWindow)
            {
                report.Add(new SeoFinding("sitemap.news.stale", SeoSeverity.Warning, "A news entry is older than 48 hours; Google accepts only recent articles in a news sitemap.", url.Loc));
            }
        }

        private static void ValidateVideo(SeoReport report, SitemapVideo video, string page)
        {
            if (!IsHttpUrl(video.ThumbnailLoc))
            {
                report.Add(new SeoFinding("sitemap.video.thumbnail", SeoSeverity.Error, "A video thumbnail must be an absolute http or https URL.", page));
            }
            if (video.durationSeconds.HasValue && (video.durationSeconds.Value < 1 || video.durationSeconds.Value > 28800))
            {
                report.Add(new SeoFinding("sitemap.video.duration", SeoSeverity.Error, "Video duration must be between 1 and 28800 seconds.", page));
            }
            ValidateVideoSource(report, video, page);
        }

        private static void ValidateVideos(SeoReport report, SitemapUrl url)
        {
            string page = url.Loc;
            for (int videoIndex = 0; videoIndex < url.Videos.Count; videoIndex++)
            {
                ValidateVideo(report, url.Videos[videoIndex], page);
            }
        }

        private static void ValidateVideoSource(SeoReport report, SitemapVideo video, string page)
        {
            if (string.IsNullOrWhiteSpace(video.ContentLoc) && string.IsNullOrWhiteSpace(video.PlayerLoc))
            {
                report.Add(new SeoFinding("sitemap.video.source", SeoSeverity.Error, "A video needs a content loc or a player loc.", page));
            }
            else if (!string.IsNullOrWhiteSpace(video.ContentLoc) && !IsHttpUrl(video.ContentLoc))
            {
                report.Add(new SeoFinding("sitemap.video.content", SeoSeverity.Error, "A video content loc must be an absolute URL.", page));
            }
            else if (!string.IsNullOrWhiteSpace(video.PlayerLoc) && !IsHttpUrl(video.PlayerLoc))
            {
                report.Add(new SeoFinding("sitemap.video.player", SeoSeverity.Error, "A video player loc must be an absolute URL.", page));
            }
        }
    }

    /// <summary>A built sitemap set: the documents, the URLs they are served at, and the index when there is more than one.</summary>
    public sealed class SitemapSet
    {
        internal SitemapSet(IReadOnlyList<string> documents, IReadOnlyList<string> locations, string? index)
        {
            Documents = documents;
            Locations = locations;
            Index = index;
        }

        /// <summary>The urlset documents, in order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<string> Documents { get; }

        /// <summary>The sitemapindex, or null when one document is enough.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? Index { get; }

        /// <summary>The absolute URL of each document, in order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<string> Locations { get; }
    }

    /// <summary>Renders a <c>sitemapindex</c> that points at the documents <see cref="SitemapBuilder.Build"/> produces.</summary>
    public static class SitemapIndex
    {
        /// <summary>Renders the index document.</summary>
        /// <param name="sitemapLocations">Absolute URLs of the sitemap documents. At least one.</param>
        /// <param name="lastModified">When the set last changed, when known.</param>
        /// <returns>The sitemap index XML.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="sitemapLocations"/> is null.</exception>
        /// <exception cref="ArgumentException">A location is relative, or no location is given.</exception>
        public static string Build(IEnumerable<string> sitemapLocations, DateTimeOffset? lastModified = null)
        {
            if (sitemapLocations == null)
            {
                throw new ArgumentNullException(nameof(sitemapLocations));
            }

            List<string> locations = new List<string>(sitemapLocations);
            if (locations.Count == 0)
            {
                throw new ArgumentException("A sitemap index needs at least one sitemap.", nameof(sitemapLocations));
            }

            StringBuilder builder = new StringBuilder();
            builder.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
            builder.Append("<sitemapindex xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">\n");

            for (int i = 0; i < locations.Count; i++)
            {
                string location = locations[i];
                if (!Uri.TryCreate(location, UriKind.Absolute, out Uri? uri)
                    || (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) && !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal)))
                {
                    throw new ArgumentException("A sitemap index location must be an absolute http or https URL.", nameof(sitemapLocations));
                }

                builder.Append("  <sitemap>\n");
                builder.Append("    <loc>").Append(SitemapBuilder.Escape(location)).Append("</loc>\n");
                if (lastModified.HasValue)
                {
                    builder.Append("    <lastmod>").Append(SitemapBuilder.IsoDate(lastModified.Value)).Append("</lastmod>\n");
                }
                builder.Append("  </sitemap>\n");
            }

            builder.Append("</sitemapindex>\n");
            return builder.ToString();
        }
    }
}
