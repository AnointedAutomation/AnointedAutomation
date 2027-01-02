// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace AnointedAutomation.SEO.Sitemaps
{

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
