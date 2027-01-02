// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Sitemaps
{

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
}
