// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing a Shopify fulfillment event.
/// </summary>
public class FulfillmentEvent : ShopifyObject
{
    /// <summary>
    /// The fulfillment event's street address.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("address1", Order = -989)]
    public string? Address1 { get; set; }

    /// <summary>
    /// The city in which the fulfillment event occurred.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("city", Order = -993)]
    public string? City { get; set; }

    /// <summary>
    /// The country in which the fulfillment event occurred.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("country", Order = -990)]
    public string? Country { get; set; }

    /// <summary>
    /// The date and time when the fulfillment event was created.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("created_at", Order = -1000)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// The estimated date of delivery.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-986)]
    [JsonProperty("estimated_delivery_at", Order = -986)]
    public DateTimeOffset? EstimatedDeliveryAt { get; set; }

    /// <summary>
    /// The unique numeric identifier for the fulfillment.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("fulfillment_id", Order = -997)]
    public long? FulfillmentId { get; set; }

    /// <summary>
    /// The date and time when the fulfillment event occurred
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("happened_at", Order = -995)]
    public DateTimeOffset? HappenedAt { get; set; }

    /// <summary>
    /// Geographic coordinate specifying the north/south location of a fulfillment event.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-988)]
    [JsonProperty("latitude", Order = -988)]
    public decimal? Latitude { get; set; }

    /// <summary>
    /// Geographic coordinate specifying the east/west location of a fulfillment event.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-987)]
    [JsonProperty("longitude", Order = -987)]
    public decimal? Longitude { get; set; }

    /// <summary>
    /// An arbitrary message describing the status.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("message", Order = -994)]
    public string? Message { get; set; }

    /// <summary>
    /// The unique numeric identifier for the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("order_id", Order = -999)]
    public long? OrderId { get; set; }

    /// <summary>
    /// The province in which the fulfillment event occurred.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("province", Order = -992)]
    public string? Province { get; set; }

    /// <summary>
    /// The unique numeric identifier for the shop.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("shop_id", Order = -998)]
    public long? ShopId { get; set; }

    /// <summary>
    /// The status of the fulfillment event. Valid values are 'confirmed', 'in_transit',
    /// 'out_for_delivery', 'delivered' and 'failure'
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("status", Order = -996)]
    public string? Status { get; set; }

    /// <summary>
    /// The date and time when the fulfillment event was last modified.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-985)]
    [JsonProperty("updated_at", Order = -985)]
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>
    /// The zip code in the location in which the fulfillment event occurred.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("zip", Order = -991)]
    public string? Zip { get; set; }
}