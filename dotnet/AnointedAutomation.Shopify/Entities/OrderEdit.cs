// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing a Shopify order edit.
/// </summary>
public class OrderEdit : ShopifyObject
{
    /// <summary>
    /// Unique identifier of the app who created the order edit.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("app_id", Order = -1000)]
    public long? AppId { get; set; }

    /// <summary>
    /// The date and time when the order was edited in Shopify.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("created_at", Order = -999)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// Changes to line items
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("line_items", Order = -994)]
    public OrderEditLineItems? LineItems { get; set; }

    /// <summary>
    /// A flag indicating whether the customer should be notified.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("notify_customer", Order = -998)]
    public bool? NotifyCustomer { get; set; }

    /// <summary>
    /// The unique numeric identifier for the order associated to this edit
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("order_id", Order = -997)]
    public long? OrderId { get; set; }

    /// <summary>
    /// The text of an optional note that a shop owner can attach to the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("staff_note", Order = -996)]
    public string? StaffNote { get; set; }

    /// <summary>
    /// The unique numerical identifier of the user that made this edit
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("user_id", Order = -995)]
    public long? UserId { get; set; }
}