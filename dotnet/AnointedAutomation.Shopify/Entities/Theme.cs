// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An entity representing a Shopify theme.
/// </summary>
public class Theme : ShopifyObject
{
    /// <summary>
    /// The date and time when the theme was created.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("created_at", Order = -1000)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// The name of the theme.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("name", Order = -999)]
    public string? Name { get; set; }
    /// <summary>
    /// Indicates if the theme can currently be previewed.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("previewable", Order = -996)]
    public bool? Previewable { get; set; }

    /// <summary>
    /// Indicates if files are still being copied into place for this theme.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("processing", Order = -995)]
    public bool? Processing { get; set; }


    /// <summary>
    /// Specifies how the theme is being used within the shop. Known values are 'main', 'mobile' and 'unpublished'.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("role", Order = -998)]
    public string? Role { get; set; }

    /// <summary>
    /// The theme's store id. Can be null if not published in the store.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("theme_store_id", Order = -994)]
    public long? ThemeStoreId { get; set; }

    /// <summary>
    /// The date and time when the theme was last updated.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("updated_at", Order = -997)]
    public DateTimeOffset? UpdatedAt { get; set; }
}