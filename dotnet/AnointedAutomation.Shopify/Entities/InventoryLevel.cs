// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify inventory level.</summary>
public class InventoryLevel
{
    /// <summary>
    /// The GraphQL Admin API Id
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("admin_graphql_api_id", Order = 0)]
    public string? AdminGraphQLAPIId { get; set; }

    /// <summary>
    /// The quantity of inventory items available for sale. Returns null if the inventory item is not tracked.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("available", Order = 3)]
    public long? Available { get; set; }

    /// <summary>
    /// The unique identifier of the inventory item that the inventory level belongs to.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("inventory_item_id", Order = 1)]
    public long? InventoryItemId { get; set; }

    /// <summary>
    /// The unique identifier of the location that the inventory level belongs to.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("location_id", Order = 2)]
    public long? LocationId { get; set; }

    /// <summary>
    /// The date and time when the inventory level was last modified.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(4)]
    [JsonProperty("updated_at", Order = 4)]
    public DateTimeOffset? UpdatedAt { get; set; }
}