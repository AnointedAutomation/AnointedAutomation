// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify price based shipping rate.</summary>
public class PriceBasedShippingRate : ShopifyObject
{
    /// <summary>
    /// Maximum order price
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("max_order_subtotal", Order = -997)]
    public decimal? MaxOrderSubtotal { get; set; }

    /// <summary>
    /// Minimum order price
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("min_order_subtotal", Order = -999)]
    public decimal? MinOrderSubtotal { get; set; }

    /// <summary>
    /// The name of the price based shipping rate, specified by the user.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("name", Order = -1000)]
    public string? Name { get; set; }

    /// <summary>
    /// Rate amount
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("price", Order = -998)]
    public decimal? Price { get; set; }

    /// <summary>
    /// Shipping zone id
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("shipping_zone_id", Order = -996)]
    public long? ShippingZoneId { get; set; }
}