// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify assigned location.</summary>
public class AssignedLocation
{
    /// <summary>
    ///  The street address of the assigned location.
    /// </summary>
    [JsonProperty("address1")]
    public string? Address1 { get; set; }

    /// <summary>
    /// An optional additional field for the street address of the assigned location.
    /// </summary>
    [JsonProperty("address2")]
    public string? Address2 { get; set; }

    /// <summary>
    /// The city of the assigned location.
    /// </summary>
    [JsonProperty("city")]
    public string? City { get; set; }

    /// <summary>
    /// The two-letter code for the country of the assigned location.
    /// </summary>
    [JsonProperty("country_code")]
    public string? CountryCode { get; set; }

    /// <summary>
    /// The ID of the assigned location.
    /// </summary>
    [JsonProperty("location_id")]
    public string? LocationId { get; set; }

    /// <summary>
    /// The name of the assigned location.
    /// </summary>
    [JsonProperty("name")]
    public string? Name { get; set; }

    /// <summary>
    /// The phone number of the assigned location.
    /// </summary>
    [JsonProperty("phone")]
    public string? Phone { get; set; }

    /// <summary>
    /// The province of the assigned location.
    /// </summary>
    [JsonProperty("province")]
    public string? Province { get; set; }

    /// <summary>
    ///  The ZIP code of the assigned location.
    /// </summary>
    [JsonProperty("zip")]
    public string? Zip { get; set; }
}