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
    /// Original fulfillment order
    /// </summary>
    [JsonProperty("original_fulfillment_order")]
    public FulfillmentOrder? OriginalFulfillmentOrder { get; set; }

    /// <summary>
    /// Moved fulfillment order
    /// </summary>
    [JsonProperty("moved_fulfillment_order")]
    public FulfillmentOrder? MovedFulfillmentOrder { get; set; }

    /// <summary>
    /// Remaining fulfillment order if anything remains.
    /// </summary>
    [JsonProperty("remaining_fulfillment_order")]
    public FulfillmentOrder? RemainingFulfillmentOrder { get; set; }

}