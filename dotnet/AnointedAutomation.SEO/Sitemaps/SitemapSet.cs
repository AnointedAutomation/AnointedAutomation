// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace AnointedAutomation.SEO.Sitemaps
{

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
}
