// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;

namespace AnointedAutomation.SEO.JsonLd
{

    /// <summary>
    /// A schema.org <c>LocalBusiness</c>. The name and postal address are required and have no defaults.
    /// </summary>
    public sealed class JsonLdLocalBusiness : JsonLdNode
    {
        /// <summary>Creates a local business.</summary>
        /// <param name="name">The business name. Not null or empty.</param>
        /// <param name="address">The postal address. Not null.</param>
        /// <exception cref="ArgumentException">The name is null or empty.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="address"/> is null.</exception>
        public JsonLdLocalBusiness(string name, JsonLdPostalAddress address)
            : base("LocalBusiness")
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A local business needs a name.", nameof(name));
            }
            if (address == null)
            {
                throw new ArgumentNullException(nameof(address));
            }
            Name = name;
            Address = address;
        }

        /// <summary>The postal address.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        public JsonLdPostalAddress Address { get; }

        /// <summary>The business coordinates.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
        public JsonLdGeo? Geo { get; init; }

        /// <summary>The business image URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
        public string? Image { get; init; }

        /// <summary>The business name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        public string Name { get; }

        /// <summary>Opening hours in schema.org short form, for example <c>Mo-Fr 09:00-17:00</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
        public IReadOnlyList<string>? OpeningHours { get; init; }

        /// <summary>A price range hint, for example <c>$$</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
        public string? PriceRange { get; init; }

        /// <summary>The phone number, preferably in international form.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
        public string? Telephone { get; init; }

        /// <summary>The business site URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
        public string? Url { get; init; }

        /// <summary>Validates the address, URLs and the recommended contact and hours properties.</summary>
        /// <param name="report">The report to fill.</param>
        protected override void ValidateCore(SeoReport report)
        {
            SeoReport addressReport = Address.Validate();
            for (int i = 0; i < addressReport.Findings.Count; i++)
            {
                report.Add(addressReport.Findings[i]);
            }
            JsonLdRules.CheckUrl(report, "jsonld.localBusiness.url.invalid", Url, "url", SeoSeverity.Warning);
            JsonLdRules.CheckUrl(report, "jsonld.localBusiness.image.invalid", Image, "image", SeoSeverity.Warning);
            if (string.IsNullOrWhiteSpace(Telephone))
            {
                report.Add(new SeoFinding("jsonld.localBusiness.telephone.missing", SeoSeverity.Warning, "Google recommends a telephone number.", Name));
            }
            if (OpeningHours == null || OpeningHours.Count == 0)
            {
                report.Add(new SeoFinding("jsonld.localBusiness.hours.missing", SeoSeverity.Info, "Add openingHours so agents can answer 'are they open'.", Name));
            }
        }

        /// <summary>Writes the business's members, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="properties">The JSON object to fill.</param>
        protected override void WriteProperties(JsonObject properties)
        {
            properties["name"] = Name;
            JsonObject address = new JsonObject();
            Address.WriteTo(address);
            properties["address"] = address;
            JsonLdRules.Put(properties, "telephone", Telephone);
            JsonLdRules.Put(properties, "priceRange", PriceRange);
            JsonLdRules.Put(properties, "url", Url);
            JsonLdRules.Put(properties, "image", Image);
            JsonLdRules.PutList(properties, "openingHours", OpeningHours);
            if (Geo != null)
            {
                JsonObject geo = new JsonObject();
                Geo.WriteTo(geo);
                properties["geo"] = geo;
            }
        }
    }
}
