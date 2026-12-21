// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing a Shopify collect.
/// </summary>
public class Collect : ShopifyObject
{
    /// <summary>
    /// The id of the custom collection containing the product.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("collection_id", Order = -1000)]
    public long? CollectionId { get; set; }

    /// <summary>
    /// The date and time when the collect was created. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("created_at", Order = -998)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// A number specifying the manually sorted position of this product in a custom collection. The first position is 1. This value only applies when the custom collection is viewed using the Manual sort order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("position", Order = -996)]
    public long? Position { get; set; }

    /// <summary>
    /// The unique numeric identifier for the product in the custom collection.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("product_id", Order = -999)]
    public long? ProductId { get; set; }

    /// <summary>
    /// This is the same value as position but padded with leading zeroes to make it alphanumeric-sortable.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("sort_value", Order = -995)]
    public string? SortValue { get; set; }

    /// <summary>
    /// The date and time when the collect was last updated. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("updated_at", Order = -997)]
    public DateTimeOffset? UpdatedAt { get; set; }
}
