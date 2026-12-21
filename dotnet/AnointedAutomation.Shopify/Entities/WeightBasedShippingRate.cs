// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify weight based shipping rate.</summary>
public class WeightBasedShippingRate : ShopifyObject
{
    /// <summary>
    /// Name of weight based rate
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("name", Order = -998)]
    public string? Name { get; set; }

    /// <summary>
    /// Rate amount
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("price", Order = -997)]
    public decimal? Price { get; set; }

    /// <summary>
    /// Shipping zone id
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("shipping_zone_id", Order = -996)]
    public long? ShippingZoneId { get; set; }

    /// <summary>
    /// Maximum order weight
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("weight_high", Order = -999)]
    public decimal? WeightHigh { get; set; }

    /// <summary>
    /// Minimum order weight
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("weight_low", Order = -1000)]
    public decimal? WeightLow { get; set; }
}