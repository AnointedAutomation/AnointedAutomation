// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System.Collections.Generic;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing Shopify fulfillment shipping options.
/// </summary>
public class FulfillmentShipping
{
    /// <summary>
    /// The fulfillment order line items that have to be fulfilled.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(4)]
    [JsonProperty("line_items_by_fulfillment_order", Order = 4)]
    public IEnumerable<LineItemsByFulfillmentOrder>? FulfillmentRequestOrderLineItems { get; set; }

    /// <summary>
    /// An optional message for the fulfillment request.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("message", Order = 0)]
    public string? Message { get; set; }

    /// <summary>
    /// A flag indicating whether the customer should be notified. If set to true, an email will be
    /// sent when the fulfillment is created or updated. The default value is false for fulfillments
    /// on any orders created initially through the API. For all other orders, the default value is true.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("notify_customer", Order = 1)]
    public bool? NotifyCustomer { get; set; }

    /// <summary>
    /// The address of the fulfillment location.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("origin_address", Order = 3)]
    public FulfillmentOriginAddress? OriginAddress { get; set; }

    /// <summary>
    /// If applicable tracking details for the package.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("tracking_info", Order = 2)]
    public TrackingInfo? TrackingInfo { get; set; }
}