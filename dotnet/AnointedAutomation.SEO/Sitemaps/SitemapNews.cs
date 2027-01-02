// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.SEO.Sitemaps
{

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
}
