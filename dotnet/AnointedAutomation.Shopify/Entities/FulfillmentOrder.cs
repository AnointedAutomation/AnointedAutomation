// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing a Shopify fulfillment order.
/// </summary>
public class FulfillmentOrder : ShopifyObject
{
    /// <summary>
    /// The fulfillment order's assigned location
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("assigned_location", Order = -990)]
    public AssignedLocation? AssignedLocation { get; set; }

    /// <summary>
    /// The ID of the location that has been assigned to do the work.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("assigned_location_id", Order = -998)]
    public long? AssignedLocationId { get; set; }


    /// <summary>
    /// The date and time when the fulfillment order was created in Shopify.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-984)]
    [JsonProperty("created_at", Order = -984)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// The type of method used to transfer a product or service to a customer
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("delivery_method", Order = -989)]
    public DeliveryMethod? DeliveryMethod { get; set; }

    /// <summary>
    /// The datetime (in UTC) when the fulfillment order is ready for fulfillment. When this datetime is reached, a scheduled fulfillment
    /// order is automatically transitioned to open. For more information about fulfillment statuses, refer to the status property.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-988)]
    [JsonProperty("fulfill_at", Order = -988)]
    public DateTimeOffset? FulfillAt { get; set; }

    /// <summary>
    /// The latest date and time by which all items in the fulfillment order need to be fulfilled.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-987)]
    [JsonProperty("fulfill_by", Order = -987)]
    public DateTimeOffset? FulfilledBy { get; set; }

    /// <summary>
    /// A list of requests sent by the merchant to the fulfillment service for this fulfillment order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-986)]
    [JsonProperty("fulfillment_holds", Order = -986)]
    public IEnumerable<FulfillmentHold>? FulfillmentHolds { get; set; }

    /// <summary>
    /// Destination for the fulfillment.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("destination", Order = -995)]
    public FulfillmentOrderDestination? FulfillmentOrderDestination { get; set; }

    /// <summary>
    /// Represents line items belonging to a fulfillment order:
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("line_items", Order = -994)]
    public IEnumerable<FulfillmentOrderLineItem>? FulfillmentOrderLineItems { get; set; }

    /// <summary>
    /// The international duties relevant to the fulfillment order. The method of duties payment.Valid values:
    /// <br>DAP: Delivered at place.</br>
    /// <br>DDP: Delivered duty paid.</br>
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-985)]
    [JsonProperty("international_duties", Order = -985)]
    public FulfillmentInternationalDuties? InternationalDuties { get; set; }

    /// <summary>
    /// A list of requests sent by the merchant to the fulfillment service for this fulfillment order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("merchant_requests", Order = -991)]
    public IEnumerable<MerchantRequest>? MerchantRequests { get; set; }

    /// <summary>
    /// The ID of the order that's associated with the fulfillment order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("order_id", Order = -999)]
    public long? OrderId { get; set; }

    /// <summary>
    /// Followings actions can be performed on this fulfillment order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("outgoing_requests", Order = -992)]
    public IEnumerable<OutgoingRequest>? OutgoingRequests { get; set; }

    /// <summary>
    /// The status of the fulfillment order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("request_status", Order = -997)]
    public string? RequestStatus { get; set; }

    /// <summary>
    /// The ID of the shop that's associated with the fulfillment order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("shop_id", Order = -1000)]
    public long? ShopId { get; set; }

    /// <summary>
    /// "open".
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("status", Order = -996)]
    public string? Status { get; set; }
    /// <summary>
    /// Followings actions can be performed on this fulfillment order.
    /// <br>create_fulfillment</br>
    /// <br>request_fulfillment</br>
    /// <br>cancel_fulfillment_order</br>
    /// <br>request_cancellation</br>
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("supported_actions", Order = -993)]
    public IEnumerable<string>? SupportedActions { get; set; }

    /// <summary>
    /// The date and time when the fulfillment order was last modified.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-983)]
    [JsonProperty("updated_at", Order = -983)]
    public DateTimeOffset? UpdatedAt { get; set; }
}