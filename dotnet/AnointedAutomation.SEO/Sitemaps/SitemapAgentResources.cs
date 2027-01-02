// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Sitemaps
{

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
}
