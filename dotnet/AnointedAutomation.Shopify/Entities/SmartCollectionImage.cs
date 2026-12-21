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
    /// The date the image was created.
    /// </summary>
    [JsonProperty("created_at")]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// The image's source URL.
    /// </summary>
    [JsonProperty("src")]
    public string? Src { get; set; }

    /// <summary>
    /// The image's base64 attachment, used when creating an image.
    /// </summary>
    [JsonProperty("attachment")]
    public string? Attachment { get; set; }

    /// <summary>
    /// Width of the image in pixels.
    /// </summary>
    [JsonProperty("width")]
    public int? Width { get; set; }

    /// <summary>
    /// Height of the image in pixels.
    /// </summary>
    [JsonProperty("height")]
    public int? Height { get; set; }

    /// <summary>
    /// Alternative text that describes the collection image.
    /// </summary>
    [JsonProperty("alt")]
    public string? Alt { get; set; }
}