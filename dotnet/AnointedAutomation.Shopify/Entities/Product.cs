// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An entity representing a Shopify product.
/// </summary>
public class Product : ShopifyObject
{
    /// <summary>
    /// The description of the product, complete with HTML formatting.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("body_html", Order = -999)]
    public string? BodyHtml { get; set; }

    /// <summary>
    /// The date and time when the product was created. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("created_at", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -998)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// A human-friendly unique string for the Product automatically generated from its title.
    /// They are used by the Liquid templating language to refer to objects.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("handle", Order = -993)]
    public string? Handle { get; set; }

    /// <summary>
    /// A list of image objects, each one representing an image associated with the product.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-986)]
    [JsonProperty("images", Order = -986)]
    public IEnumerable<ProductImage>? Images { get; set; }

    /// <summary>
    /// Additional metadata about the <see cref="Product"/>. Note: This is not naturally returned with a <see cref="Product"/> response, as
    /// Shopify will not return <see cref="Product"/> metafields unless specified. Instead, you need to query metafields through the Shopify metafields API.
    /// Uses include: Creating, updating, and deserializing webhook bodies that include them.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-985)]
    [JsonProperty("metafields", Order = -985)]
    public IEnumerable<MetaField>? Metafields { get; set; }

    /// <summary>
    /// Custom product property names like "Size", "Color", and "Material".
    /// Products are based on permutations of these options.
    /// A product may have a maximum of 3 options. 255 characters limit each.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-987)]
    [JsonProperty("options", Order = -987)]
    public IEnumerable<ProductOption>? Options { get; set; }

    /// <summary>
    /// A categorization that a product can be tagged with, commonly used for filtering and searching.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("product_type", Order = -994)]
    public string? ProductType { get; set; }

    /// <summary>
    /// The date and time when the product was published. The API returns this value in ISO 8601 format.
    /// Set to NULL to unpublish a product
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("published_at", DefaultValueHandling = DefaultValueHandling.Include, NullValueHandling = NullValueHandling.Include, Order = -996)]
    public DateTimeOffset? PublishedAt { get; set; }

    /// <summary>
    /// The sales channels in which the product is visible.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("published_scope", Order = -991)]
    public string? PublishedScope { get; set; }

    /// <summary>
    /// The status of the product
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("status", Order = -989)]
    public string? Status { get; set; }

    /// <summary>
    /// A categorization that a product can be tagged with, commonly used for filtering and searching.
    /// Each comma-separated tag has a character limit of 255.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("tags", Order = -990)]
    public string? Tags { get; set; }

    /// <summary>
    /// The suffix of the liquid template being used.
    /// By default, the original template is called product.liquid, without any suffix.
    /// Any additional templates will be: product.suffix.liquid.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("template_suffix", Order = -992)]
    public string? TemplateSuffix { get; set; }

    /// <summary>
    /// The name of the product. In a shop's catalog, clicking on a product's title takes you to that product's page.
    /// On a product's page, the product's title typically appears in a large font.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("title", Order = -1000)]
    public string? Title { get; set; }

    /// <summary>
    /// The date and time when the product was last modified. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("updated_at", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -997)]
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>
    /// The GraphQL IDs of all of the product's variants
    /// See https://shopify.dev/docs/api/admin/migrate/new-product-model/api-updates#webhook-updates
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-984)]
    [JsonProperty("variant_gids", Order = -984)]
    public IEnumerable<ShopifyObjectGid>? VariantGids { get; set; }

    /// <summary>
    /// A list of variant objects, each one representing a slightly different version of the product.
    /// For example, if a product comes in different sizes and colors, each size and color permutation (such as "small black", "medium black", "large blue"), would be a variant.
    /// To reorder variants, update the product with the variants in the desired order.The position attribute on the variant will be ignored.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-988)]
    [JsonProperty("variants", Order = -988)]
    public IEnumerable<ProductVariant>? Variants { get; set; }

    /// <summary>
    /// The name of the vendor of the product.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("vendor", Order = -995)]
    public string? Vendor { get; set; }
}