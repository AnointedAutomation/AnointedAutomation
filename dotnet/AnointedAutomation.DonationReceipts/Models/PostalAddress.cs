// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DonationReceipts
{
    /// <summary>
    /// A postal address as it is printed on a receipt or a year-end statement. Free text on purpose: no geocoding and
    /// no country data is bundled.
    /// </summary>
    public sealed class PostalAddress
    {
        /// <summary>Creates a postal address.</summary>
        /// <param name="line1">Street and number.</param>
        /// <param name="line2">Second street line, when there is one.</param>
        /// <param name="city">City.</param>
        /// <param name="region">State, province or region.</param>
        /// <param name="postalCode">Postal code.</param>
        /// <param name="countryCode">ISO 3166-1 alpha-2 country code.</param>
        public PostalAddress(string line1, string? line2, string city, string region, string postalCode, string countryCode)
        {
            Line1 = line1;
            Line2 = line2;
            City = city;
            Region = region;
            PostalCode = postalCode;
            CountryCode = countryCode;
        }

        /// <summary>Street and number.</summary>
        public string Line1 { get; }

        /// <summary>Second street line, when there is one.</summary>
        public string? Line2 { get; }

        /// <summary>City.</summary>
        public string City { get; }

        /// <summary>State, province or region.</summary>
        public string Region { get; }

        /// <summary>Postal code.</summary>
        public string PostalCode { get; }

        /// <summary>ISO 3166-1 alpha-2 country code.</summary>
        public string CountryCode { get; }
    }
}
