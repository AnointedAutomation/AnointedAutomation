// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify meta field.</summary>
public class MetaField : ShopifyObject
{
    /// <summary>
    /// The date and time when the metafield was created.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("created_at", Order = -1000)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// Additional information about the metafield.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("description", Order = -994)]
    public string? Description { get; set; }

    /// <summary>
    /// Identifier for the metafield (maximum of 30 characters).
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("key", Order = -998)]
    public string? Key { get; set; }

    /// <summary>
    /// Container for a set of metadata. Namespaces help distinguish between metadata you created and metadata created by another individual with a similar namespace (maximum of 20 characters).
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("namespace", Order = -995)]
    public string? Namespace { get; set; }


    /// <summary>
    /// The Id of the Shopify Resource that the metafield is associated with. This value could be the id of things like product, order, variant, collection.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("owner_id", Order = -993)]
    public long? OwnerId { get; set; }

    /// <summary>
    /// The name of the Shopify Resource that the metafield is associated with. This could be things like product, order, variant, collection.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("owner_resource", Order = -992)]
    public string? OwnerResource { get; set; }

    /// <summary>
    /// The metafield's information type. See https://shopify.dev/apps/metafields/definitions/types for a full list of types.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("type", Order = -996)]
    public string? Type { get; set; }
    /// <summary>
    /// The date and time when the metafield was last updated.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("updated_at", Order = -999)]
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>
    /// Information to be stored as metadata. Must be either a string or an int.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("value", Order = -997)]
    public object? Value { get; set; }
}