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
    /// <summary>
    /// The id of the product associated with the image.
    /// </summary>
    [JsonProperty("product_id")]
    public long? ProductId { get; set; }

    /// <summary>
    /// The order of the product image in the list. The first product image is at position 1 and is the "main" image for the product.
    /// </summary>
    [JsonProperty("position")]
    public int? Position { get; set; }

    /// <summary>
    /// The date and time when the product image was created. The API returns this value in ISO 8601 format.
    /// </summary>
    [JsonProperty("created_at")]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// The date and time when the product image was last modified. The API returns this value in ISO 8601 format.
    /// </summary>
    [JsonProperty("updated_at")]
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>
    /// Specifies the location of the product image.
    /// </summary>
    [JsonProperty("src")]
    public string? Src { get; set; }

    /// <summary>
    /// Specifies the file name of the image when creating a <see cref="ProductImage"/>, where it's then converted into the <see cref="Src"/> path
    /// </summary>
    [JsonProperty("filename", DefaultValueHandling = DefaultValueHandling.Ignore)]
    public string? Filename { get; set; }

    /// <summary>
    /// A base64 image attachment. Only used when creating a <see cref="ProductImage"/>, where it's then converted into the <see cref="Src"/>.
    /// </summary>
    [JsonProperty("attachment")]
    public string? Attachment { get; set; }

    /// <summary>
    /// An array of variant ids associated with the image.
    /// </summary>
    [JsonProperty("variant_ids")]
    public IEnumerable<long>? VariantIds { get; set; }

    /// <summary>Gets or sets the height.</summary>
    [JsonProperty("height")]
    public int? Height { get; set; }

    /// <summary>Gets or sets the width.</summary>
    [JsonProperty("width")]
    public int? Width { get; set; }

    /// <summary>Gets or sets the alt.</summary>
    [JsonProperty("alt")]
    public string? Alt { get; set; }

    /// <summary>
    /// Additional metadata about the <see cref="ProductImage"/>. Note: This is not naturally returned with a <see cref="ProductImage"/> response, as
    /// Shopify will not return <see cref="ProductImage"/> metafields unless specified. Instead, you need to query metafields through the Shopify metafields API. 
    /// Uses include: Creating, updating, and deserializing webhook bodies that include them.
    /// </summary>
    [JsonProperty("metafields")]
    public IEnumerable<MetaField>? Metafields { get; set; }
}