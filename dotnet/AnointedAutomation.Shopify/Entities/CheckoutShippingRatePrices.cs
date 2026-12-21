// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify checkout shipping rate prices.</summary>
public class CheckoutShippingRatePrices
{
    /// <summary>Gets or sets the subtotal price.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("subtotalPrice", Order = 2)]
    public string? SubtotalPrice { get; set; }

    /// <summary>Gets or sets the total price.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("totalPrice", Order = 1)]
    public string? TotalPrice { get; set; }

    /// <summary>Gets or sets the total tax.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("totalTax", Order = 0)]
    public string? TotalTax { get; set; }
}