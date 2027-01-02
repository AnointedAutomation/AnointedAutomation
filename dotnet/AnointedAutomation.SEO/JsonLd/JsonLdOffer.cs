// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;

namespace AnointedAutomation.SEO.JsonLd
{

    /// <summary>
    /// A schema.org <c>Offer</c>: the price and availability of one product. Price and currency are required and have
    /// no defaults; everything else is optional.
    /// </summary>
    public sealed class JsonLdOffer
    {
        /// <summary>Creates an offer.</summary>
        /// <param name="price">The price as a decimal string, for example <c>9.99</c>. Not null or empty.</param>
        /// <param name="priceCurrency">The three-letter ISO 4217 currency, for example <c>USD</c>. Not null or empty.</param>
        /// <exception cref="ArgumentException">The price or currency is null or empty.</exception>
        public JsonLdOffer(string price, string priceCurrency)
        {
            if (string.IsNullOrWhiteSpace(price))
            {
                throw new ArgumentException("An offer needs a price.", nameof(price));
            }
            if (string.IsNullOrWhiteSpace(priceCurrency))
            {
                throw new ArgumentException("An offer needs a price currency.", nameof(priceCurrency));
            }
            Price = price;
            PriceCurrency = priceCurrency;
        }

        /// <summary>A <see cref="JsonLdAvailability"/> value, for example <see cref="JsonLdAvailability.InStock"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? Availability { get; init; }

        /// <summary>A <see cref="JsonLdItemCondition"/> value; omitted when the product is new.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public string? ItemCondition { get; init; }

        /// <summary>The price as a decimal string, for example <c>9.99</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Price { get; }

        /// <summary>The three-letter ISO 4217 currency, for example <c>USD</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string PriceCurrency { get; }

        /// <summary>The last date the price is valid, rendered as a date.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public DateTimeOffset? PriceValidUntil { get; init; }

        /// <summary>The seller's name; written as an <c>Organization</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public string? SellerName { get; init; }

        /// <summary>The offer's own URL, when it differs from the product URL.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? Url { get; init; }

        /// <summary>Validates the price, currency, availability and URLs.</summary>
        /// <returns>A report with one finding per problem.</returns>
        public SeoReport Validate()
        {
            SeoReport report = new SeoReport();
            if (!decimal.TryParse(Price, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amount) || amount < 0)
            {
                report.Add(new SeoFinding("jsonld.offer.price.invalid", SeoSeverity.Error, "The price must be a non-negative decimal written with a dot.", Price));
            }
            if (PriceCurrency.Length != 3 || !string.Equals(PriceCurrency, PriceCurrency.ToUpperInvariant(), StringComparison.Ordinal))
            {
                report.Add(new SeoFinding("jsonld.offer.currency.invalid", SeoSeverity.Warning, "The price currency should be a three-letter uppercase ISO 4217 code, for example USD.", PriceCurrency));
            }
            JsonLdRules.CheckUrl(report, "jsonld.offer.url.invalid", Url, "url", SeoSeverity.Warning);
            JsonLdRules.CheckUrl(report, "jsonld.offer.availability.invalid", Availability, "availability", SeoSeverity.Warning);
            JsonLdRules.CheckUrl(report, "jsonld.offer.condition.invalid", ItemCondition, "itemCondition", SeoSeverity.Warning);
            return report;
        }

        /// <summary>Writes the offer's members, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="target">The JSON object to fill.</param>
        /// <exception cref="ArgumentNullException"><paramref name="target"/> is null.</exception>
        public void WriteTo(JsonObject target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            target["@type"] = "Offer";
            target["price"] = Price;
            target["priceCurrency"] = PriceCurrency;
            JsonLdRules.Put(target, "availability", Availability);
            JsonLdRules.Put(target, "url", Url);
            if (PriceValidUntil != null)
            {
                target["priceValidUntil"] = PriceValidUntil.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }
            JsonLdRules.Put(target, "itemCondition", ItemCondition);
            if (!string.IsNullOrWhiteSpace(SellerName))
            {
                target["seller"] = new JsonObject
                {
                    ["@type"] = "Organization",
                    ["name"] = SellerName
                };
            }
        }
    }
}
