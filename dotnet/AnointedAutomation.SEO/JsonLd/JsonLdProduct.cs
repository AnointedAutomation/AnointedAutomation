// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;

namespace AnointedAutomation.SEO.JsonLd
{
    /// <summary>
    /// A schema.org <c>Product</c> for merchant listing and product snippet rich results. The name and at least one
    /// offer are required and have no defaults.
    /// </summary>
    public sealed class JsonLdProduct : JsonLdNode
    {
        /// <summary>Creates a product.</summary>
        /// <param name="name">The product name. Not null or empty.</param>
        /// <param name="offers">At least one offer. Not null or empty.</param>
        /// <exception cref="ArgumentException">The name is null or empty, or no offer is supplied.</exception>
        public JsonLdProduct(string name, IEnumerable<JsonLdOffer> offers)
            : base("Product")
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A product needs a name.", nameof(name));
            }
            if (offers == null)
            {
                throw new ArgumentException("A product needs offers.", nameof(offers));
            }
            List<JsonLdOffer> list = new List<JsonLdOffer>(offers);
            if (list.Count == 0)
            {
                throw new ArgumentException("A product needs at least one offer.", nameof(offers));
            }
            Name = name;
            Offers = list;
        }

        /// <summary>The product's aggregate rating.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
        public JsonLdAggregateRating? AggregateRating { get; init; }

        /// <summary>The brand name, written as a <c>Brand</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
        public string? Brand { get; init; }

        /// <summary>The product description.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
        public string? Description { get; init; }

        /// <summary>The GTIN, GTIN-8, UPC, EAN or ISBN value.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
        public string? Gtin { get; init; }

        /// <summary>The GTIN property to write the value under; <c>gtin13</c> when omitted.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
        public string? GtinType { get; init; }

        /// <summary>The product images; Google asks for at least one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
        public IReadOnlyList<string>? Images { get; init; }

        /// <summary>The product name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        public string Name { get; }

        /// <summary>The product's offers, one per variant or seller.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        public IReadOnlyList<JsonLdOffer> Offers { get; }

        /// <summary>The stock keeping unit.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
        public string? Sku { get; init; }

        /// <summary>The canonical product URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
        public string? Url { get; init; }

        /// <summary>Validates the product against the Google product snippet requirements.</summary>
        /// <param name="report">The report to fill.</param>
        protected override void ValidateCore(SeoReport report)
        {
            if (Images == null || Images.Count == 0)
            {
                report.Add(new SeoFinding("jsonld.product.image.missing", SeoSeverity.Warning, "Google asks for at least one product image.", Name));
            }
            else
            {
                JsonLdRules.CheckImageList(report, "jsonld.product.image.invalid", Images, "image");
            }
            if (string.IsNullOrWhiteSpace(Description))
            {
                report.Add(new SeoFinding("jsonld.product.description.missing", SeoSeverity.Warning, "Google recommends a product description.", Name));
            }
            if (string.IsNullOrWhiteSpace(Brand))
            {
                report.Add(new SeoFinding("jsonld.product.brand.missing", SeoSeverity.Warning, "Google recommends a brand.", Name));
            }
            if (string.IsNullOrWhiteSpace(Sku) && string.IsNullOrWhiteSpace(Gtin))
            {
                report.Add(new SeoFinding("jsonld.product.identifier.missing", SeoSeverity.Info, "Add a sku or a GTIN to help matching.", Name));
            }
            JsonLdRules.CheckUrl(report, "jsonld.product.url.invalid", Url, "url", SeoSeverity.Warning);
            ValidateOffers(report);
        }

        /// <summary>Writes the product's members, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="properties">The JSON object to fill.</param>
        protected override void WriteProperties(JsonObject properties)
        {
            properties["name"] = Name;
            JsonLdRules.Put(properties, "description", Description);
            JsonLdRules.PutList(properties, "image", Images);
            if (!string.IsNullOrWhiteSpace(Brand))
            {
                properties["brand"] = new JsonObject
                {
                    ["@type"] = "Brand",
                    ["name"] = Brand
                };
            }
            JsonLdRules.Put(properties, "sku", Sku);
            if (!string.IsNullOrWhiteSpace(Gtin))
            {
                properties[string.IsNullOrWhiteSpace(GtinType) ? "gtin13" : GtinType] = Gtin;
            }
            JsonLdRules.Put(properties, "url", Url);
            JsonArray offers = new JsonArray();
            for (int i = 0; i < Offers.Count; i++)
            {
                JsonObject offer = new JsonObject();
                Offers[i].WriteTo(offer);
                offers.Add(offer);
            }
            properties["offers"] = offers;
            if (AggregateRating != null)
            {
                JsonObject rating = new JsonObject();
                AggregateRating.WriteTo(rating);
                properties["aggregateRating"] = rating;
            }
        }

        private void ValidateOffers(SeoReport report)
        {
            for (int i = 0; i < Offers.Count; i++)
            {
                SeoReport offerReport = Offers[i].Validate();
                for (int j = 0; j < offerReport.Findings.Count; j++)
                {
                    report.Add(offerReport.Findings[j]);
                }
            }
            if (AggregateRating != null)
            {
                SeoReport ratingReport = AggregateRating.Validate();
                for (int j = 0; j < ratingReport.Findings.Count; j++)
                {
                    report.Add(ratingReport.Findings[j]);
                }
            }
        }
    }
}
