// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify fulfillment order destination.</summary>
public class FulfillmentOrderDestination : ShopifyObject
{
    /// <summary>
    /// The street address of the assigned location.
    /// </summary>
    [JsonProperty("address1")]
    public string? Address1 { get; set; }

    /// <summary>
    /// An optional additional field for the street address of the assigned location.
    /// </summary>
    [JsonProperty("address2")]
    public string? Address2 { get; set; }

    /// <summary>
    /// The city of the destination.
    /// </summary>
    [JsonProperty("city")]
    public string? City { get; set; }

    /// <summary>
    /// The company of the destination.
    /// </summary>
    [JsonProperty("company")]
    public string? Company { get; set; }

    /// <summary>
    /// The country of the destination.
    /// </summary>
    [JsonProperty("country")]
    public string? Country { get; set; }

    /// <summary>
    /// The email of the customer at the destination.
    /// </summary>
    [JsonProperty("email")]
    public string? Email { get; set; }

    /// <summary>
    /// The first name of the customer at the destination.
    /// </summary>
    [JsonProperty("first_name")]
    public string? FirstName { get; set; }

    /// <summary>
    /// The last name of the customer at the destination.
    /// </summary>
    [JsonProperty("last_name")]
    public string? LastName { get; set; }

    /// <summary>
    /// The phone number of the customer at the destination.
    /// </summary>
    [JsonProperty("phone")]
    public string? Phone { get; set; }

    /// <summary>
    /// The province of the destination.
    /// </summary>
    [JsonProperty("province")]
    public string? Province { get; set; }

    /// <summary>
    /// The ZIP code of the destination.
    /// </summary>
    [JsonProperty("zip")]
    public string? Zip { get; set; }
}