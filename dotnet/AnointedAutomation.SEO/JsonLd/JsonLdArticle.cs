// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;

namespace AnointedAutomation.SEO.JsonLd
{

    /// <summary>
    /// A schema.org <c>Article</c>. Headline, author, publication date and image are required by Google and have no
    /// defaults.
    /// </summary>
    public sealed class JsonLdArticle : JsonLdNode
    {
        /// <summary>Creates an article.</summary>
        /// <param name="headline">The article headline. Not null or empty.</param>
        /// <param name="author">The author. Not null.</param>
        /// <param name="datePublished">When the article was published.</param>
        /// <param name="image">The lead image URL. Not null or empty.</param>
        /// <exception cref="ArgumentException">The headline or image is null or empty.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="author"/> is null.</exception>
        public JsonLdArticle(string headline, JsonLdPerson author, DateTimeOffset datePublished, string image)
            : base("Article")
        {
            if (string.IsNullOrWhiteSpace(headline))
            {
                throw new ArgumentException("An article needs a headline.", nameof(headline));
            }
            if (author == null)
            {
                throw new ArgumentNullException(nameof(author));
            }
            if (string.IsNullOrWhiteSpace(image))
            {
                throw new ArgumentException("An article needs an image.", nameof(image));
            }
            Headline = headline;
            Author = author;
            DatePublished = datePublished;
            Image = image;
        }

        /// <summary>The author.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        public JsonLdPerson Author { get; }

        /// <summary>When the article was last modified.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
        public DateTimeOffset? DateModified { get; init; }

        /// <summary>When the article was published.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
        public DateTimeOffset DatePublished { get; }

        /// <summary>The article description.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
        public string? Description { get; init; }

        /// <summary>The article headline.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        public string Headline { get; }

        /// <summary>The lead image URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
        public string Image { get; }

        /// <summary>The publisher; Google recommends one with a logo.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
        public JsonLdOrganization? Publisher { get; init; }

        /// <summary>The section or category.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
        public string? Section { get; init; }

        /// <summary>The canonical article URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
        public string? Url { get; init; }

        /// <summary>Validates the headline length, dates, URLs and the recommended publisher.</summary>
        /// <param name="report">The report to fill.</param>
        protected override void ValidateCore(SeoReport report)
        {
            if (Headline.Length > 110)
            {
                report.Add(new SeoFinding("jsonld.article.headline.tooLong", SeoSeverity.Warning, "Google renders roughly 110 characters of the headline.", Headline));
            }
            JsonLdRules.CheckIsoDate(report, "jsonld.article.datePublished.implausible", DatePublished, "datePublished");
            if (DateModified == null)
            {
                report.Add(new SeoFinding("jsonld.article.dateModified.missing", SeoSeverity.Info, "Add dateModified so agents can tell how fresh the article is.", Headline));
            }
            JsonLdRules.CheckUrl(report, "jsonld.article.image.invalid", Image, "image", SeoSeverity.Warning);
            JsonLdRules.CheckUrl(report, "jsonld.article.url.invalid", Url, "url", SeoSeverity.Warning);
            if (Publisher == null)
            {
                report.Add(new SeoFinding("jsonld.article.publisher.missing", SeoSeverity.Warning, "Google recommends a publisher with a logo.", Headline));
            }
            else
            {
                SeoReport publisherReport = Publisher.Validate();
                for (int i = 0; i < publisherReport.Findings.Count; i++)
                {
                    report.Add(publisherReport.Findings[i]);
                }
            }
            SeoReport authorReport = Author.Validate();
            for (int i = 0; i < authorReport.Findings.Count; i++)
            {
                report.Add(authorReport.Findings[i]);
            }
        }

        /// <summary>Writes the article's members, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="properties">The JSON object to fill.</param>
        protected override void WriteProperties(JsonObject properties)
        {
            properties["headline"] = Headline;
            JsonLdRules.Put(properties, "description", Description);
            properties["image"] = Image;
            properties["datePublished"] = DatePublished.ToString("yyyy-MM-ddTHH:mm:ssK", CultureInfo.InvariantCulture);
            if (DateModified != null)
            {
                properties["dateModified"] = DateModified.Value.ToString("yyyy-MM-ddTHH:mm:ssK", CultureInfo.InvariantCulture);
            }
            JsonObject author = new JsonObject();
            Author.WriteTo(author);
            properties["author"] = author;
            JsonLdRules.Put(properties, "url", Url);
            JsonLdRules.Put(properties, "articleSection", Section);
            if (Publisher != null)
            {
                JsonObject publisher = new JsonObject();
                Publisher.WriteNested(publisher);
                properties["publisher"] = publisher;
            }
        }
    }
}
