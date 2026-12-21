// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing a Shopify fulfillment.
/// </summary>
public class Fulfillment : ShopifyObject
{
    /// <summary>
    /// The date and time when the fulfillment was created.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("created_at", Order = -1000)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// This property is undocumented by Shopify. It appears to be the shipping address of the order
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("destination", Order = -992)]
    public Address? Destination { get; set; }

    /// <summary>
    /// This property is undocumented by Shopify. It appears to be the customer's email address
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("email", Order = -994)]
    public string? Email { get; set; }

    /// <summary>
    /// A historical record of each item in the fulfillment.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("line_items", Order = -999)]
    public IEnumerable<LineItem>? LineItems { get; set; }

    /// <summary>
    /// The unique identifier of the location that the fulfillment should be processed for.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("location_id", Order = -995)]
    public long? LocationId { get; set; }

    /// <summary>Gets or sets the name.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-982)]
    [JsonProperty("name", Order = -982)]
    public string? Name { get; set; }


    /// <summary>
    /// A flag indicating whether the customer should be notified. If set to true, an email will be
    /// sent when the fulfillment is created or updated. The default value is false for fulfillments
    /// on any orders created initially through the API. For all other orders, the default value is true.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("notify_customer", Order = -993)]
    public bool? NotifyCustomer { get; set; }

    /// <summary>
    /// The unique numeric identifier for the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("order_id", Order = -998)]
    public long? OrderId { get; set; }


    /// <summary>
    /// The address of the fulfillment location.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-981)]
    [JsonProperty("origin_address", Order = -981)]
    public FulfillmentOriginAddress? OriginAddress { get; set; }

    /// <summary>
    /// A textfield with information about the receipt.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("receipt", Order = -997)]
    public object? Receipt { get; set; }

    /// <summary>
    /// This property is undocumented by Shopify.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-984)]
    [JsonProperty("service", Order = -984)]
    public string? Service { get; set; }

    /// <summary>
    /// This property is undocumented by Shopify.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-983)]
    [JsonProperty("shipment_status", Order = -983)]
    public string? ShipmentStatus { get; set; }

    /// <summary>
    /// The status of the fulfillment. Valid values are 'pending', 'open', 'success', 'cancelled',
    /// 'error' and 'failure'.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("status", Order = -996)]
    public string? Status { get; set; }

    /// <summary>
    /// The name of the shipping company.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("tracking_company", Order = -991)]
    public string? TrackingCompany { get; set; }

    /// <summary>
    /// The shipping number, provided by the shipping company. If multiple tracking numbers
    /// exist (<see cref="TrackingNumbers"/>), returns the first number.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("tracking_number", Order = -990)]
    public string? TrackingNumber { get; set; }

    /// <summary>
    /// A list of shipping numbers, provided by the shipping company. May be null.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("tracking_numbers", Order = -989)]
    public IEnumerable<string>? TrackingNumbers { get; set; }

    /// <summary>
    /// The tracking url, provided by the shipping company. May be null. If multiple tracking URLs
    /// exist (<see cref="TrackingUrls"/>), returns the first URL.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-988)]
    [JsonProperty("tracking_url", Order = -988)]
    public string? TrackingUrl { get; set; }

    /// <summary>
    /// An array of one or more tracking urls, provided by the shipping company. May be null.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-987)]
    [JsonProperty("tracking_urls", Order = -987)]
    public IEnumerable<string>? TrackingUrls { get; set; }

    /// <summary>
    /// The date and time when the fulfillment was last modified.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-986)]
    [JsonProperty("updated_at", Order = -986)]
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>
    /// States the name of the inventory management service.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-985)]
    [JsonProperty("variant_inventory_management", Order = -985)]
    public string? VariantInventoryManagement { get; set; }
}