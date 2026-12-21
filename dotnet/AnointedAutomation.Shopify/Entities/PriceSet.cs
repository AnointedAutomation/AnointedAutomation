// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify price set.</summary>
public class PriceSet
{
    /// <summary>Gets or sets the presentment money.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("presentment_money", Order = 1)]
    public Price? PresentmentMoney { get; set; }

    /// <summary>Gets or sets the shop money.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("shop_money", Order = 0)]
    public Price? ShopMoney { get; set; }
}