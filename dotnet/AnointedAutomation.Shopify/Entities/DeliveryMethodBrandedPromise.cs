// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify delivery method branded promise.</summary>
public class DeliveryMethodBrandedPromise
{
    /// <summary>
    /// The handle of the branded promise. For example: `shop_promise`
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("handle", Order = 1)]
    public string? Handle { get; set; }

    /// <summary>
    /// The name of the branded promise. For example: `Shop Promise`.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("name", Order = 0)]
    public string? Name { get; set; }
}
