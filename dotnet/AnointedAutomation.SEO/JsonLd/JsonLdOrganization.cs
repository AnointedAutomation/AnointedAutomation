// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;

namespace AnointedAutomation.SEO.JsonLd
{

    /// <summary>
    /// A schema.org <c>Organization</c> for logo and knowledge panel rich results. The name and URL are required and
    /// have no defaults.
    /// </summary>
    public sealed class JsonLdOrganization : JsonLdNode
    {
        /// <summary>Creates an organization.</summary>
        /// <param name="name">The organization name. Not null or empty.</param>
        /// <param name="url">The organization's site URL. Not null or empty.</param>
        /// <exception cref="ArgumentException">The name or URL is null or empty.</exception>
        public JsonLdOrganization(string name, string url)
            : base("Organization")
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("An organization needs a name.", nameof(name));
            }
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentException("An organization needs a url.", nameof(url));
            }
            Name = name;
            Url = url;
        }

        /// <summary>A short description.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
        public string? Description { get; init; }

        /// <summary>The logo URL; Google requires one for the logo rich result.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
        public string? Logo { get; init; }

        /// <summary>The organization name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        public string Name { get; }

        /// <summary>Profile URLs (social accounts, directories).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
        public IReadOnlyList<string>? SameAs { get; init; }

        /// <summary>The organization's site URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        public string Url { get; }

        /// <summary>Validates the URLs and the recommended logo.</summary>
        /// <param name="report">The report to fill.</param>
        protected override void ValidateCore(SeoReport report)
        {
            JsonLdRules.CheckUrl(report, "jsonld.organization.url.invalid", Url, "url", SeoSeverity.Error);
            if (string.IsNullOrWhiteSpace(Logo))
            {
                report.Add(new SeoFinding("jsonld.organization.logo.missing", SeoSeverity.Warning, "Google requires a logo for the organization logo rich result.", Name));
            }
            else
            {
                JsonLdRules.CheckUrl(report, "jsonld.organization.logo.invalid", Logo, "logo", SeoSeverity.Warning);
            }
            if (SameAs != null)
            {
                for (int i = 0; i < SameAs.Count; i++)
                {
                    JsonLdRules.CheckUrl(report, "jsonld.organization.sameAs.invalid", SameAs[i], "sameAs[" + i + "]", SeoSeverity.Warning);
                }
            }
        }

        /// <summary>Writes the organization's members, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="properties">The JSON object to fill.</param>
        protected override void WriteProperties(JsonObject properties)
        {
            properties["name"] = Name;
            properties["url"] = Url;
            JsonLdRules.Put(properties, "logo", Logo);
            JsonLdRules.Put(properties, "description", Description);
            JsonLdRules.PutList(properties, "sameAs", SameAs);
        }
    }
}
