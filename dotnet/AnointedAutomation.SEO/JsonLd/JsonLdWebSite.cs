// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;

namespace AnointedAutomation.SEO.JsonLd
{

    /// <summary>
    /// A schema.org <c>WebSite</c> with the optional sitelinks search box. The name and URL are required and have no
    /// defaults.
    /// </summary>
    public sealed class JsonLdWebSite : JsonLdNode
    {
        /// <summary>Creates a web site.</summary>
        /// <param name="name">The site name. Not null or empty.</param>
        /// <param name="url">The site URL. Not null or empty.</param>
        /// <exception cref="ArgumentException">The name or URL is null or empty.</exception>
        public JsonLdWebSite(string name, string url)
            : base("WebSite")
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A web site needs a name.", nameof(name));
            }
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentException("A web site needs a url.", nameof(url));
            }
            Name = name;
            Url = url;
        }

        /// <summary>The site name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        public string Name { get; }

        /// <summary>The sitelinks search box action.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
        public JsonLdSearchAction? SearchAction { get; init; }

        /// <summary>The site URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        public string Url { get; }

        /// <summary>Validates the URL and the sitelinks action.</summary>
        /// <param name="report">The report to fill.</param>
        protected override void ValidateCore(SeoReport report)
        {
            JsonLdRules.CheckUrl(report, "jsonld.webSite.url.invalid", Url, "url", SeoSeverity.Error);
            if (SearchAction == null)
            {
                report.Add(new SeoFinding("jsonld.webSite.searchAction.missing", SeoSeverity.Warning, "Add a SearchAction to qualify for the sitelinks search box.", Name));
                return;
            }
            SeoReport actionReport = SearchAction.Validate();
            for (int i = 0; i < actionReport.Findings.Count; i++)
            {
                report.Add(actionReport.Findings[i]);
            }
        }

        /// <summary>Writes the site's members, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="properties">The JSON object to fill.</param>
        protected override void WriteProperties(JsonObject properties)
        {
            properties["name"] = Name;
            properties["url"] = Url;
            if (SearchAction != null)
            {
                JsonObject action = new JsonObject();
                SearchAction.WriteTo(action);
                properties["potentialAction"] = action;
            }
        }
    }
}
