// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing a Shopify payments balance.
/// </summary>
public class ShopifyPaymentsBalance
{
    /// <summary>Gets or sets the amount.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("amount", Order = 1)]
    public decimal? Amount { get; set; }

    /// <summary>Gets or sets the currency.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("currency", Order = 0)]
    public string? Currency { get; set; }
}