// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Sitemaps
{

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
