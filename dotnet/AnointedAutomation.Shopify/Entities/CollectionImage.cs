// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify collection image.</summary>
public class CollectionImage 
{
    /// <summary>
    /// An image attached to a collection returned as Base64-encoded binary data.
    /// </summary>
    [JsonProperty("attachment")]
    public string? Attachment { get; set; }
        
    /// <summary>
    /// The source URL that specifies the location of the image.
    /// </summary>
    [JsonProperty("src")]
    public string? Src { get; set; }
        
    /// <summary>
    /// The alternative text that describes the collection image.
    /// </summary>
    [JsonProperty("alt")]
    public string? Alt { get; set; }
        
    /// <summary>
    /// The time and date (ISO 8601 format) when the image was added to the collection.
    /// </summary>
    [JsonProperty("created_at")]
    public DateTimeOffset? CreatedAt { get; set; }
        
    /// <summary>
    /// The width of the image in pixels.
    /// </summary>
    [JsonProperty("width")]
    public int Width { get; set; }
        
    /// <summary>
    /// The height of the image in pixels.
    /// </summary>
    [JsonProperty("height")]
    public int Height { get; set; }
}