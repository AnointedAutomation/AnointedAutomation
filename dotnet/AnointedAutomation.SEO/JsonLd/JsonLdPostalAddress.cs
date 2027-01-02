// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;

namespace AnointedAutomation.SEO.JsonLd
{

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
}
