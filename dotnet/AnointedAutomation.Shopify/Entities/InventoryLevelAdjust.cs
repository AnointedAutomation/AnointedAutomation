// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify inventory level adjust.</summary>
public class InventoryLevelAdjust
{
    /// <summary>
    /// The quantity adjust of inventory items.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("available_adjustment", Order = 2)]
    public int? AvailableAdjustment { get; set; }

    /// <summary>
    /// The unique identifier of the inventory item that the inventory level belongs to.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("inventory_item_id", Order = 0)]
    public long? InventoryItemId { get; set; }

    /// <summary>
    /// The unique identifier of the location that the inventory level belongs to.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("location_id", Order = 1)]
    public long? LocationId { get; set; }
}