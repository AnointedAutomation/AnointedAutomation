// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing the image for a <see cref="SmartCollection"/>.
/// </summary>
public class SmartCollectionImage
{
    /// <summary>
    /// Alternative text that describes the collection image.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(5)]
    [JsonProperty("alt", Order = 5)]
    public string? Alt { get; set; }

    /// <summary>
    /// The image's base64 attachment, used when creating an image.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("attachment", Order = 2)]
    public string? Attachment { get; set; }

    /// <summary>
    /// The date the image was created.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("created_at", Order = 0)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// Height of the image in pixels.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(4)]
    [JsonProperty("height", Order = 4)]
    public int? Height { get; set; }

    /// <summary>
    /// The image's source URL.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("src", Order = 1)]
    public string? Src { get; set; }

    /// <summary>
    /// Width of the image in pixels.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("width", Order = 3)]
    public int? Width { get; set; }
}