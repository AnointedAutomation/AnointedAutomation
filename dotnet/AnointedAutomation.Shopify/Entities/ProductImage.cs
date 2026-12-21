// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing a product image.
/// </summary>
public class ProductImage : ShopifyObject
{
    /// <summary>Gets or sets the alt.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("alt", Order = -990)]
    public string? Alt { get; set; }

    /// <summary>
    /// A base64 image attachment. Only used when creating a <see cref="ProductImage"/>, where it's then converted into the <see cref="Src"/>.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("attachment", Order = -994)]
    public string? Attachment { get; set; }

    /// <summary>
    /// The date and time when the product image was created. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("created_at", Order = -998)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// Specifies the file name of the image when creating a <see cref="ProductImage"/>, where it's then converted into the <see cref="Src"/> path
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("filename", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -995)]
    public string? Filename { get; set; }

    /// <summary>Gets or sets the height.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("height", Order = -992)]
    public int? Height { get; set; }

    /// <summary>
    /// Additional metadata about the <see cref="ProductImage"/>. Note: This is not naturally returned with a <see cref="ProductImage"/> response, as
    /// Shopify will not return <see cref="ProductImage"/> metafields unless specified. Instead, you need to query metafields through the Shopify metafields API.
    /// Uses include: Creating, updating, and deserializing webhook bodies that include them.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("metafields", Order = -989)]
    public IEnumerable<MetaField>? Metafields { get; set; }

    /// <summary>
    /// The order of the product image in the list. The first product image is at position 1 and is the "main" image for the product.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("position", Order = -999)]
    public int? Position { get; set; }

    /// <summary>
    /// The id of the product associated with the image.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("product_id", Order = -1000)]
    public long? ProductId { get; set; }

    /// <summary>
    /// Specifies the location of the product image.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("src", Order = -996)]
    public string? Src { get; set; }

    /// <summary>
    /// The date and time when the product image was last modified. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("updated_at", Order = -997)]
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>
    /// An array of variant ids associated with the image.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("variant_ids", Order = -993)]
    public IEnumerable<long>? VariantIds { get; set; }

    /// <summary>Gets or sets the width.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("width", Order = -991)]
    public int? Width { get; set; }
}