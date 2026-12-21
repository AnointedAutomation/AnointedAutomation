// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;

namespace AnointedAutomation.SEO.JsonLd
{
    /// <summary>The schema.org <c>availability</c> values Google accepts on an offer.</summary>
    public static class JsonLdAvailability
    {

        /// <summary>Back ordered.</summary>
        public const string BackOrder = "https://schema.org/BackOrder";
        /// <summary>In stock.</summary>
        public const string InStock = "https://schema.org/InStock";

        /// <summary>In store only.</summary>
        public const string InStoreOnly = "https://schema.org/InStoreOnly";

        /// <summary>Limited availability.</summary>
        public const string LimitedAvailability = "https://schema.org/LimitedAvailability";

        /// <summary>Available online only.</summary>
        public const string OnlineOnly = "https://schema.org/OnlineOnly";

        /// <summary>Out of stock.</summary>
        public const string OutOfStock = "https://schema.org/OutOfStock";

        /// <summary>Available for pre-order.</summary>
        public const string PreOrder = "https://schema.org/PreOrder";

        /// <summary>Sold out.</summary>
        public const string SoldOut = "https://schema.org/SoldOut";
    }

    /// <summary>The schema.org <c>itemCondition</c> values Google accepts on an offer.</summary>
    public static class JsonLdItemCondition
    {

        /// <summary>A damaged product.</summary>
        public const string DamagedCondition = "https://schema.org/DamagedCondition";
        /// <summary>A new product.</summary>
        public const string NewCondition = "https://schema.org/NewCondition";

        /// <summary>A refurbished product.</summary>
        public const string RefurbishedCondition = "https://schema.org/RefurbishedCondition";

        /// <summary>A used product.</summary>
        public const string UsedCondition = "https://schema.org/UsedCondition";
    }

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

    /// <summary>
    /// A schema.org <c>AggregateRating</c>. The rating value and the rating count are required and have no defaults.
    /// </summary>
    public sealed class JsonLdAggregateRating
    {
        /// <summary>Creates an aggregate rating.</summary>
        /// <param name="ratingValue">The average rating, between <paramref name="worstRating"/> and <paramref name="bestRating"/>.</param>
        /// <param name="ratingCount">How many ratings the average covers; must be at least 1.</param>
        /// <param name="bestRating">The top of the scale. Required; there is no default.</param>
        /// <param name="worstRating">The bottom of the scale. Required; there is no default.</param>
        /// <exception cref="ArgumentOutOfRangeException">The count is below 1 or the scale is inverted.</exception>
        public JsonLdAggregateRating(double ratingValue, int ratingCount, double bestRating, double worstRating)
        {
            if (ratingCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(ratingCount), "An aggregate rating needs at least one rating.");
            }
            if (bestRating <= worstRating)
            {
                throw new ArgumentOutOfRangeException(nameof(bestRating), "bestRating must be greater than worstRating.");
            }
            RatingValue = ratingValue;
            RatingCount = ratingCount;
            BestRating = bestRating;
            WorstRating = worstRating;
        }

        /// <summary>The top of the rating scale.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public double BestRating { get; }

        /// <summary>How many ratings the average covers.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int RatingCount { get; }

        /// <summary>The average rating.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public double RatingValue { get; }

        /// <summary>The bottom of the rating scale.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public double WorstRating { get; }

        /// <summary>Validates that the average sits on the declared scale.</summary>
        /// <returns>A report with one finding per problem.</returns>
        public SeoReport Validate()
        {
            SeoReport report = new SeoReport();
            if (RatingValue < WorstRating || RatingValue > BestRating)
            {
                report.Add(new SeoFinding("jsonld.rating.value.outOfRange", SeoSeverity.Error, "The rating value must sit between worstRating and bestRating.", RatingValue.ToString(CultureInfo.InvariantCulture)));
            }
            return report;
        }

        /// <summary>Writes the rating's members, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="target">The JSON object to fill.</param>
        /// <exception cref="ArgumentNullException"><paramref name="target"/> is null.</exception>
        public void WriteTo(JsonObject target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            target["@type"] = "AggregateRating";
            target["ratingValue"] = RatingValue;
            target["ratingCount"] = RatingCount;
            target["bestRating"] = BestRating;
            target["worstRating"] = WorstRating;
        }
    }

    /// <summary>
    /// A schema.org <c>SearchAction</c> for the <c>WebSite</c> sitelinks search box. The target template is required
    /// and must contain <c>{search_term_string}</c>.
    /// </summary>
    public sealed class JsonLdSearchAction
    {
        /// <summary>Creates a search action.</summary>
        /// <param name="target">The search URL template, for example <c>https://example.com/search?q={search_term_string}</c>.</param>
        /// <exception cref="ArgumentException"><paramref name="target"/> is null or empty.</exception>
        public JsonLdSearchAction(string target)
        {
            if (string.IsNullOrWhiteSpace(target))
            {
                throw new ArgumentException("A search action needs a target URL template.", nameof(target));
            }
            Target = target;
        }

        /// <summary>The search URL template.</summary>
        public string Target { get; }

        /// <summary>Validates the template.</summary>
        /// <returns>A report with one finding per problem.</returns>
        public SeoReport Validate()
        {
            SeoReport report = new SeoReport();
            if (!Target.Contains("{search_term_string}", StringComparison.Ordinal))
            {
                report.Add(new SeoFinding("jsonld.searchAction.template.invalid", SeoSeverity.Error, "The search target must contain the {search_term_string} placeholder.", Target));
            }
            if (!JsonLdRules.IsAbsoluteHttpUrl(Target.Replace("{search_term_string}", "test", StringComparison.Ordinal)))
            {
                report.Add(new SeoFinding("jsonld.searchAction.target.invalid", SeoSeverity.Warning, "The search target should be an absolute http(s) URL.", Target));
            }
            return report;
        }

        /// <summary>Writes the action's members, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="target">The JSON object to fill.</param>
        /// <exception cref="ArgumentNullException"><paramref name="target"/> is null.</exception>
        public void WriteTo(JsonObject target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            target["@type"] = "SearchAction";
            target["target"] = new JsonObject
            {
                ["@type"] = "EntryPoint",
                ["urlTemplate"] = Target
            };
            target["query-input"] = "required name=search_term_string";
        }
    }

    /// <summary>
    /// A schema.org <c>PostalAddress</c>. Street, locality, postal code and country are required and have no defaults.
    /// </summary>
    public sealed class JsonLdPostalAddress
    {
        /// <summary>Creates a postal address.</summary>
        /// <param name="streetAddress">The street and number. Not null or empty.</param>
        /// <param name="addressLocality">The city or town. Not null or empty.</param>
        /// <param name="postalCode">The postal or ZIP code. Not null or empty.</param>
        /// <param name="addressCountry">The ISO 3166-1 country code or name. Not null or empty.</param>
        /// <exception cref="ArgumentException">A required part is null or empty.</exception>
        public JsonLdPostalAddress(string streetAddress, string addressLocality, string postalCode, string addressCountry)
        {
            if (string.IsNullOrWhiteSpace(streetAddress))
            {
                throw new ArgumentException("An address needs a street.", nameof(streetAddress));
            }
            if (string.IsNullOrWhiteSpace(addressLocality))
            {
                throw new ArgumentException("An address needs a locality.", nameof(addressLocality));
            }
            if (string.IsNullOrWhiteSpace(postalCode))
            {
                throw new ArgumentException("An address needs a postal code.", nameof(postalCode));
            }
            if (string.IsNullOrWhiteSpace(addressCountry))
            {
                throw new ArgumentException("An address needs a country.", nameof(addressCountry));
            }
            StreetAddress = streetAddress;
            AddressLocality = addressLocality;
            PostalCode = postalCode;
            AddressCountry = addressCountry;
        }

        /// <summary>The ISO 3166-1 country code or name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string AddressCountry { get; }

        /// <summary>The city or town.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string AddressLocality { get; }

        /// <summary>The state, province or region.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string? AddressRegion { get; init; }

        /// <summary>The postal or ZIP code.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string PostalCode { get; }

        /// <summary>The street and number.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string StreetAddress { get; }

        /// <summary>Validates the country code shape.</summary>
        /// <returns>A report with one finding per problem.</returns>
        public SeoReport Validate()
        {
            SeoReport report = new SeoReport();
            if (AddressCountry.Length > 3)
            {
                report.Add(new SeoFinding("jsonld.address.country.loose", SeoSeverity.Warning, "Prefer the two-letter ISO 3166-1 country code.", AddressCountry));
            }
            return report;
        }

        /// <summary>Writes the address's members, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="target">The JSON object to fill.</param>
        /// <exception cref="ArgumentNullException"><paramref name="target"/> is null.</exception>
        public void WriteTo(JsonObject target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            target["@type"] = "PostalAddress";
            target["streetAddress"] = StreetAddress;
            target["addressLocality"] = AddressLocality;
            JsonLdRules.Put(target, "addressRegion", AddressRegion);
            target["postalCode"] = PostalCode;
            target["addressCountry"] = AddressCountry;
        }
    }

    /// <summary>A schema.org <c>GeoCoordinates</c> pair.</summary>
    public sealed class JsonLdGeo
    {
        /// <summary>Creates a coordinate pair.</summary>
        /// <param name="latitude">Latitude in decimal degrees, between -90 and 90.</param>
        /// <param name="longitude">Longitude in decimal degrees, between -180 and 180.</param>
        /// <exception cref="ArgumentOutOfRangeException">A coordinate is outside its range.</exception>
        public JsonLdGeo(double latitude, double longitude)
        {
            if (latitude < -90 || latitude > 90)
            {
                throw new ArgumentOutOfRangeException(nameof(latitude), "Latitude must be between -90 and 90.");
            }
            if (longitude < -180 || longitude > 180)
            {
                throw new ArgumentOutOfRangeException(nameof(longitude), "Longitude must be between -180 and 180.");
            }
            Latitude = latitude;
            Longitude = longitude;
        }

        /// <summary>Latitude in decimal degrees.</summary>
        public double Latitude { get; }

        /// <summary>Longitude in decimal degrees.</summary>
        public double Longitude { get; }

        /// <summary>Writes the coordinates, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="target">The JSON object to fill.</param>
        /// <exception cref="ArgumentNullException"><paramref name="target"/> is null.</exception>
        public void WriteTo(JsonObject target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            target["@type"] = "GeoCoordinates";
            target["latitude"] = Latitude;
            target["longitude"] = Longitude;
        }
    }

    /// <summary>A schema.org <c>Person</c>, used for article authors.</summary>
    public sealed class JsonLdPerson
    {
        /// <summary>Creates a person.</summary>
        /// <param name="name">The person's name. Not null or empty.</param>
        /// <exception cref="ArgumentException"><paramref name="name"/> is null or empty.</exception>
        public JsonLdPerson(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A person needs a name.", nameof(name));
            }
            Name = name;
        }

        /// <summary>The person's name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>A profile URL for the person.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? Url { get; init; }

        /// <summary>Validates the profile URL.</summary>
        /// <returns>A report with one finding per problem.</returns>
        public SeoReport Validate()
        {
            SeoReport report = new SeoReport();
            JsonLdRules.CheckUrl(report, "jsonld.person.url.invalid", Url, "url", SeoSeverity.Warning);
            return report;
        }

        /// <summary>Writes the person, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="target">The JSON object to fill.</param>
        /// <exception cref="ArgumentNullException"><paramref name="target"/> is null.</exception>
        public void WriteTo(JsonObject target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            target["@type"] = "Person";
            target["name"] = Name;
            JsonLdRules.Put(target, "url", Url);
        }
    }

    /// <summary>One <c>ListItem</c> of a <c>BreadcrumbList</c>.</summary>
    public sealed class JsonLdBreadcrumbItem
    {
        /// <summary>Creates a breadcrumb item.</summary>
        /// <param name="name">The visible label. Not null or empty.</param>
        /// <param name="item">The page URL; the last crumb may omit it.</param>
        /// <exception cref="ArgumentException"><paramref name="name"/> is null or empty.</exception>
        public JsonLdBreadcrumbItem(string name, string? item = null)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A breadcrumb item needs a name.", nameof(name));
            }
            Name = name;
            Item = item;
        }

        /// <summary>The page URL, when the crumb links somewhere.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? Item { get; }

        /// <summary>The visible label.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>Writes the item at a 1-based position.</summary>
        /// <param name="target">The JSON object to fill.</param>
        /// <param name="position">The 1-based position in the trail.</param>
        /// <exception cref="ArgumentNullException"><paramref name="target"/> is null.</exception>
        public void WriteTo(JsonObject target, int position)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            target["@type"] = "ListItem";
            target["position"] = position;
            target["name"] = Name;
            JsonLdRules.Put(target, "item", Item);
        }
    }

    /// <summary>One question and its answer in an <c>FAQPage</c>.</summary>
    public sealed class JsonLdQuestion
    {
        /// <summary>Creates a question.</summary>
        /// <param name="name">The question text. Not null or empty.</param>
        /// <param name="answerText">The answer text. Not null or empty.</param>
        /// <exception cref="ArgumentException">The question or the answer is null or empty.</exception>
        public JsonLdQuestion(string name, string answerText)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A question needs text.", nameof(name));
            }
            if (string.IsNullOrWhiteSpace(answerText))
            {
                throw new ArgumentException("A question needs an answer.", nameof(answerText));
            }
            Name = name;
            AnswerText = answerText;
        }

        /// <summary>The answer text.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string AnswerText { get; }

        /// <summary>The question text.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>Writes the question, without <c>@context</c> and <c>@type</c>.</summary>
        /// <param name="target">The JSON object to fill.</param>
        /// <exception cref="ArgumentNullException"><paramref name="target"/> is null.</exception>
        public void WriteTo(JsonObject target)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            target["@type"] = "Question";
            target["name"] = Name;
            target["acceptedAnswer"] = new JsonObject
            {
                ["@type"] = "Answer",
                ["text"] = AnswerText
            };
        }
    }
}
