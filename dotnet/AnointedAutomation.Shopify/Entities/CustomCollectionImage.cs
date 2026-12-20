// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;

namespace AnointedAutomation.Shopify;

/// <summary>
/// Represents the image for a <see cref="CustomCollection"/>
/// </summary>
public class CustomCollectionImage
{
    /// <summary>
    /// Alternative text that describes the collection image.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("alt", Order = 2)]
    public string? Alt { get; set; }

    /// <summary>
    /// An image attached to a shop's theme returned as Base64-encoded binary data.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("attachment", Order = 0)]
    public string? Attachment { get; set; }

    /// <summary>
    /// The date the image was created.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("created_at", Order = 3)]
    public DateTimeOffset? Created_At { get; set; }

    /// <summary>
    /// Height of the image in pixels.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(5)]
    [JsonProperty("height", Order = 5)]
    public int? Height { get; set; }

    /// <summary>
    /// Source URL that specifies the location of the image.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("src", Order = 1)]
    public string? Src { get; set; }

    /// <summary>
    /// Width of the image in pixels.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(4)]
    [JsonProperty("width", Order = 4)]
    public int? Width { get; set; }
}