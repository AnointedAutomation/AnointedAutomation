// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>
/// A CollectionListing resource represents a <see href="https://help.shopify.com/manual/products/collections?shpxid=393b2c3e-2944-4980-AAE0-3BF579EF5D21">product collection</see>
/// that a merchant has made available to your sales channel.
/// Merchants can make collections available to your sales channel directly from their Shopify admin.
/// You can use this resource to retrieve collections that a merchant has published and display them in your marketplace.
/// You can also retrieve a list of published product IDs that belong to a published collection.
/// </summary>
public class CollectionListing
{
    /// <summary>Gets or sets the collection ID.</summary>
    [JsonProperty("collection_id")]
    public long? CollectionId { get; set; }

    /// <summary>Gets or sets the body HTML.</summary>
    [JsonProperty("body_html")]
    public string? BodyHtml { get; set; }

    /// <summary>Gets or sets the default product image.</summary>
    [JsonProperty("default_product_image")]
    public ProductImage? DefaultProductImage { get; set; }

    /// <summary>Gets or sets the image.</summary>
    [JsonProperty("image")]
    public CollectionImage[]? Image { get; set; }

    /// <summary>Gets or sets the handle.</summary>
    [JsonProperty("handle")]
    public string? Handle { get; set; }

    /// <summary>Gets or sets the published at.</summary>
    [JsonProperty("published_at")]
    public DateTimeOffset? PublishedAt { get; set; }

    /// <summary>Gets or sets the title.</summary>
    [JsonProperty("title")]
    public string? Title { get; set; }

    /// <summary>Gets or sets the sort order.</summary>
    [JsonProperty("sort_order")]
    public string? SortOrder { get; set; }

    /// <summary>Gets or sets the updated at.</summary>
    [JsonProperty("updated_at")]
    public DateTimeOffset? UpdatedAt { get; set; }
}