// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>
/// Fulfillment Order Move object
/// </summary>
public class FulfillmentOrderMove
{
    /// <summary>
    /// Moved fulfillment order
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("moved_fulfillment_order", Order = 1)]
    public FulfillmentOrder? MovedFulfillmentOrder { get; set; }

    /// <summary>
    /// Original fulfillment order
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("original_fulfillment_order", Order = 0)]
    public FulfillmentOrder? OriginalFulfillmentOrder { get; set; }

    /// <summary>
    /// Remaining fulfillment order if anything remains.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("remaining_fulfillment_order", Order = 2)]
    public FulfillmentOrder? RemainingFulfillmentOrder { get; set; }

}