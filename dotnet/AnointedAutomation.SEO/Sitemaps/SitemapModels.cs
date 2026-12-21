// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Sitemaps
{
    /// <summary>
    /// Change frequency of a sitemap entry. <see cref="None"/> means the entry does not say, and the value 0 is the
    /// undetermined member the enum convention requires; it is never written to the XML.
    /// </summary>
    public enum ChangeFrequency
    {
        /// <summary>Not stated (the element is omitted).</summary>
        None = 0,

        /// <summary><c>always</c>.</summary>
        Always = 1,

        /// <summary><c>hourly</c>.</summary>
        Hourly = 2,

        /// <summary><c>daily</c>.</summary>
        Daily = 3,

        /// <summary><c>weekly</c>.</summary>
        Weekly = 4,

        /// <summary><c>monthly</c>.</summary>
        Monthly = 5,

        /// <summary><c>yearly</c>.</summary>
        Yearly = 6,

        /// <summary><c>never</c>.</summary>
        Never = 7
    }

    /// <summary>One image of a URL entry (the image sitemap extension).</summary>
    public sealed class SitemapImage
    {
        /// <summary>Creates an image entry.</summary>
        /// <param name="loc">Absolute image URL. Not null or empty.</param>
        /// <exception cref="ArgumentException"><paramref name="loc"/> is null or empty.</exception>
        public SitemapImage(string loc)
        {
            if (string.IsNullOrWhiteSpace(loc))
            {
                throw new ArgumentException("An image needs a loc.", nameof(loc));
            }
            Loc = loc;
        }

        /// <summary>Image caption, when there is one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? Caption { get; set; }

        /// <summary>Geographic location of the image as <c>latitude,longitude</c>, when known.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? GeoLocation { get; set; }

        /// <summary>Absolute URL of a license the image is available under, when there is one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string? License { get; set; }

        /// <summary>Absolute image URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Loc { get; }

        /// <summary>Image title, when there is one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? Title { get; set; }
    }

    /// <summary>One video of a URL entry (the video sitemap extension).</summary>
    public sealed class SitemapVideo
    {
        /// <summary>Creates a video entry with the three fields the video extension requires.</summary>
        /// <param name="thumbnailLoc">Absolute thumbnail URL. Not null or empty.</param>
        /// <param name="title">Video title. Not null or empty.</param>
        /// <param name="description">Video description. Not null or empty.</param>
        /// <exception cref="ArgumentException">A required field is null or empty.</exception>
        public SitemapVideo(string thumbnailLoc, string title, string description)
        {
            if (string.IsNullOrWhiteSpace(thumbnailLoc))
            {
                throw new ArgumentException("A video needs a thumbnail loc.", nameof(thumbnailLoc));
            }
            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("A video needs a title.", nameof(title));
            }
            if (string.IsNullOrWhiteSpace(description))
            {
                throw new ArgumentException("A video needs a description.", nameof(description));
            }
            ThumbnailLoc = thumbnailLoc;
            Title = title;
            Description = description;
        }

        /// <summary>Absolute URL of the video file, when the player does not stream it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? ContentLoc { get; set; }

        /// <summary>Video description.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Description { get; }

        /// <summary>Duration in seconds (1 to 28800), when known.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public int? durationSeconds { get; set; }

        /// <summary>Absolute URL of the player page, when there is one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string? PlayerLoc { get; set; }

        /// <summary>Publication date, when known.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public DateTimeOffset? publicationDate { get; set; }

        /// <summary>Absolute thumbnail URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string ThumbnailLoc { get; }

        /// <summary>Video title.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Title { get; }
    }

    /// <summary>One news entry of a URL entry (the news sitemap extension, valid for articles from the last 48 hours).</summary>
    public sealed class SitemapNews
    {
        /// <summary>Creates a news entry with the four fields the news extension requires.</summary>
        /// <param name="publicationName">Publication name. Not null or empty.</param>
        /// <param name="language">Publication language as a BCP 47 tag, for example <c>en</c>. Not null or empty.</param>
        /// <param name="publicationDate">Publication date.</param>
        /// <param name="title">Article title. Not null or empty.</param>
        /// <exception cref="ArgumentException">A required field is null or empty.</exception>
        public SitemapNews(string publicationName, string language, DateTimeOffset publicationDate, string title)
        {
            if (string.IsNullOrWhiteSpace(publicationName))
            {
                throw new ArgumentException("A news entry needs a publication name.", nameof(publicationName));
            }
            if (string.IsNullOrWhiteSpace(language))
            {
                throw new ArgumentException("A news entry needs a language.", nameof(language));
            }
            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("A news entry needs a title.", nameof(title));
            }
            Name = publicationName;
            Language = language;
            publicationDateUtc = publicationDate;
            Title = title;
        }

        /// <summary>Publication language tag.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Language { get; }

        /// <summary>Publication name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>Publication date.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public DateTimeOffset publicationDateUtc { get; }

        /// <summary>Article title.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string Title { get; }
    }

    /// <summary>One hreflang alternate of a URL entry (the xhtml extension).</summary>
    public sealed class SitemapAlternate
    {
        /// <summary>Creates an alternate.</summary>
        /// <param name="hreflang">Language and region tag, for example <c>es-MX</c> or <c>x-default</c>. Not null or empty.</param>
        /// <param name="href">Absolute URL of the alternate. Not null or empty.</param>
        /// <exception cref="ArgumentException">A value is null or empty.</exception>
        public SitemapAlternate(string hreflang, string href)
        {
            if (string.IsNullOrWhiteSpace(hreflang))
            {
                throw new ArgumentException("An alternate needs a hreflang.", nameof(hreflang));
            }
            if (string.IsNullOrWhiteSpace(href))
            {
                throw new ArgumentException("An alternate needs an href.", nameof(href));
            }
            Hreflang = hreflang;
            Href = href;
        }

        /// <summary>Absolute URL of the alternate.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Href { get; }

        /// <summary>Language and region tag, or <c>x-default</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Hreflang { get; }
    }

    /// <summary>
    /// The agent-facing resources a site publishes. Pass one to <see cref="SitemapBuilder.AddAgentResources"/> so every
    /// enabled part of the kit is listed in sitemap.xml automatically, wherever the resource lives (the owner
    /// requirement on #692).
    /// </summary>
    public sealed class SitemapAgentResources
    {
        private readonly List<string> _feeds = new List<string>();
        private readonly List<string> _markdownPages = new List<string>();

        /// <summary>Creates the resource set for an origin.</summary>
        /// <param name="origin">Absolute site origin, for example <c>https://example.com</c>.</param>
        /// <exception cref="ArgumentException"><paramref name="origin"/> is not an absolute http(s) URL.</exception>
        public SitemapAgentResources(string origin)
        {
            if (!Uri.TryCreate(origin, UriKind.Absolute, out Uri? uri)
                || (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) && !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal)))
            {
                throw new ArgumentException("Agent resources need an absolute http or https origin.", nameof(origin));
            }
            Origin = origin.TrimEnd('/');
        }

        /// <summary>Absolute URL of the API documentation, when the site publishes one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public string? ApiDocsUrl { get; set; }

        /// <summary>Product feed paths or absolute URLs (ACP, Google Merchant/UCP).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public IList<string> Feeds { get { return _feeds; } }

        /// <summary>When the resources last changed, when known.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public DateTimeOffset? lastModified { get; set; }

        /// <summary>Include <c>/llms-full.txt</c>. Default true.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool LlmsFullTxt { get; set; } = true;

        /// <summary>Include <c>/llms.json</c>. Default true.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool LlmsJson { get; set; } = true;

        /// <summary>Include <c>/llms.txt</c>. Default true.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool LlmsTxt { get; set; } = true;

        /// <summary>Page paths or absolute URLs whose Markdown-for-agents versions are published (the <c>.md</c> URL).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IList<string> MarkdownPages { get { return _markdownPages; } }

        /// <summary>Absolute URL of the MCP server or its documentation, when the site publishes one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public string? McpUrl { get; set; }

        /// <summary>The site origin, without a trailing slash.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Origin { get; }

        /// <summary>The absolute URLs this configuration adds, in a stable order, without duplicates.</summary>
        /// <returns>The resource URLs.</returns>
        public IReadOnlyList<string> Urls()
        {
            List<string> urls = new List<string>();
            if (LlmsTxt)
            {
                urls.Add(Origin + "/llms.txt");
            }
            if (LlmsFullTxt)
            {
                urls.Add(Origin + "/llms-full.txt");
            }
            if (LlmsJson)
            {
                urls.Add(Origin + "/llms.json");
            }
            for (int i = 0; i < _markdownPages.Count; i++)
            {
                string absolute = AbsoluteFrom(_markdownPages[i]);
                urls.Add(absolute.EndsWith(".md", StringComparison.OrdinalIgnoreCase) ? absolute : absolute + ".md");
            }
            for (int i = 0; i < _feeds.Count; i++)
            {
                urls.Add(AbsoluteFrom(_feeds[i]));
            }
            if (!string.IsNullOrWhiteSpace(McpUrl))
            {
                urls.Add(McpUrl);
            }
            if (!string.IsNullOrWhiteSpace(ApiDocsUrl))
            {
                urls.Add(ApiDocsUrl);
            }

            return DistinctUrls(urls);
        }

        private string AbsoluteFrom(string value)
        {
            if (Uri.TryCreate(value, UriKind.Absolute, out Uri? uri)
                && (string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) || string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal)))
            {
                return value;
            }
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("An agent resource needs a path or an absolute URL.", nameof(value));
            }
            return value.StartsWith("/", StringComparison.Ordinal) ? Origin + value : Origin + "/" + value;
        }

        private static IReadOnlyList<string> DistinctUrls(List<string> urls)
        {
            List<string> unique = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < urls.Count; i++)
            {
                if (seen.Add(urls[i]))
                {
                    unique.Add(urls[i]);
                }
            }
            return unique;
        }
    }

    /// <summary>
    /// One <c>&lt;url&gt;</c> entry: the page URL plus optional last modification, change frequency, priority, and
    /// the image, video, news and hreflang extensions.
    /// </summary>
    public sealed class SitemapUrl
    {
        private readonly List<SitemapAlternate> _alternates = new List<SitemapAlternate>();
        private readonly List<SitemapImage> _images = new List<SitemapImage>();
        private readonly List<SitemapVideo> _videos = new List<SitemapVideo>();

        /// <summary>Creates an entry.</summary>
        /// <param name="loc">Absolute page URL. Not null or empty.</param>
        /// <param name="lastModified">When the page last changed, when known.</param>
        /// <exception cref="ArgumentException"><paramref name="loc"/> is null or empty.</exception>
        public SitemapUrl(string loc, DateTimeOffset? lastModified = null)
        {
            if (string.IsNullOrWhiteSpace(loc))
            {
                throw new ArgumentException("A sitemap entry needs a loc.", nameof(loc));
            }
            Loc = loc;
            this.lastModified = lastModified;
        }

        /// <summary>Hreflang alternates of the page (the xhtml extension).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public IList<SitemapAlternate> Alternates { get { return _alternates; } }

        /// <summary>How often the page changes; <see cref="ChangeFrequency.None"/> omits the element.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public ChangeFrequency changeFrequency { get; set; }

        /// <summary>Images of the page (the image extension).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IList<SitemapImage> Images { get { return _images; } }

        /// <summary>When the page last changed, when known.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public DateTimeOffset? lastModified { get; set; }

        /// <summary>Absolute page URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Loc { get; }

        /// <summary>News entry, for an article published in the last 48 hours.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public SitemapNews? News { get; set; }

        /// <summary>Priority between 0.0 and 1.0, when set.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public double? priority { get; set; }

        /// <summary>Videos of the page (the video extension).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public IList<SitemapVideo> Videos { get { return _videos; } }
    }
}
