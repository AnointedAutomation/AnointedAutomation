// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Sitemaps
{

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
}
