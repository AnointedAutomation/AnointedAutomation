// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An entity representing a Shopify product listing.
/// </summary>
public class ProductListing : ShopifyObject
{
    /// <summary>
    /// Available current product
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("available", Order = -1000)]
    public bool Available { get; set; }
    /// <summary>
    /// The description of the product, complete with HTML formatting.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("body_html", Order = -998)]
    public string? BodyHtml { get; set; }
    /// <summary>
    /// The date and time when the product was created. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("created_at", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -997)]
    public DateTimeOffset? CreatedAt { get; set; }
    /// <summary>
    /// A human-friendly unique string for the Product automatically generated from its title.
    /// They are used by the Liquid templating language to refer to objects.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("handle", Order = -996)]
    public string? Handle { get; set; }
    /// <summary>
    /// A list of image objects, each one representing an image associated with the product.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("images", Order = -995)]
    public IEnumerable<ProductImage>? Images { get; set; }
    /// <summary>
    /// Custom product property names like "Size", "Color", and "Material".
    /// Products are based on permutations of these options.
    /// A product may have a maximum of 3 options. 255 characters limit each.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("options", Order = -994)]
    public IEnumerable<ProductOption>? Options { get; set; }
    /// <summary>
    /// The unique identifer of the product this listing is for. The primary key for this resource.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("product_id", Order = -999)]
    public long? ProductId { get; set; }
    /// <summary>
    /// A categorization that a product can be tagged with, commonly used for filtering and searching.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("product_type", Order = -993)]
    public string? ProductType { get; set; }
    /// <summary>
    /// The date and time when the product was published. The API returns this value in ISO 8601 format.
    /// Set to NULL to unpublish a product
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("published_at", DefaultValueHandling = DefaultValueHandling.Include, NullValueHandling = NullValueHandling.Include, Order = -992)]
    public DateTimeOffset? PublishedAt { get; set; }
    /// <summary>
    /// A categorization that a product can be tagged with, commonly used for filtering and searching.
    /// Each comma-separated tag has a character limit of 255.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("tags", Order = -991)]
    public string? Tags { get; set; }
    /// <summary>
    /// The name of the product. In a shop's catalog, clicking on a product's title takes you to that product's page.
    /// On a product's page, the product's title typically appears in a large font.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("title", Order = -990)]
    public string? Title { get; set; }
    /// <summary>
    /// The date and time when the product was last modified. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("updated_at", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -989)]
    public DateTimeOffset? UpdatedAt { get; set; }
    /// <summary>
    /// A list of variant objects, each one representing a slightly different version of the product.
    /// For example, if a product comes in different sizes and colors, each size and color permutation (such as "small black", "medium black", "large blue"), would be a variant.
    /// To reorder variants, update the product with the variants in the desired order.The position attribute on the variant will be ignored.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-988)]
    [JsonProperty("variants", Order = -988)]
    public IEnumerable<ProductListingVariant>? Variants { get; set; }
    /// <summary>
    /// The name of the vendor of the product.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-987)]
    [JsonProperty("vendor", Order = -987)]
    public string? Vendor { get; set; }
}