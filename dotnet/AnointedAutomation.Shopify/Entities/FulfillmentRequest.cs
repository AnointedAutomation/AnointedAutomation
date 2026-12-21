// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System.Collections.Generic;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing a Shopify fulfillment request.
/// </summary>
public class FulfillmentRequest
{
    /// <summary>
    /// The fulfillment order line items to be requested for fulfillment. If left blank, all line items of the fulfillment order are requested for fulfillment.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("fulfillment_order_line_items", Order = 1)]
    public IEnumerable<FulfillmentRequestOrderLineItem>? FulfillmentRequestOrderLineItems { get; set; }

    /// <summary>
    /// An optional message for the fulfillment request.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("message", Order = 0)]
    public string? Message { get; set; }
}