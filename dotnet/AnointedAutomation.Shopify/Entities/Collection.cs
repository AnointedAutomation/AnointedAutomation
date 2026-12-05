// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify collection.</summary>
public class Collection : ShopifyObject
{
    /// <summary>
    /// A description of the collection, complete with HTML markup. Many templates display this on their collection pages. 
    /// </summary>
    [JsonProperty("body_html")]
    public string? BodyHtml { get; set; }
        
    /// <summary>
    /// A unique, human-readable string for the collection automatically generated from its title. This is used in themes by the Liquid templating language to refer to the collection. (limit: 255 characters)
    /// </summary>
    [JsonProperty("handle")]
    public string? Handle { get; set; }
        
    /// <summary>
    /// Image associated with the collection. 
    /// </summary>
    [JsonProperty("image")]
    public CollectionImage? Image { get; set; }
        
    /// <summary>
    /// The time and date (ISO 8601 format) when the collection was made visible. Returns null for a hidden collection. 
    /// </summary>
    [JsonProperty("published_at")]
    public DateTimeOffset? PublishedAt { get; set; }
        
    /// <summary>
    ///  Whether the collection is published to the Point of Sale channel. Valid values: `web`, `global`
    /// </summary>
    [JsonProperty("published_scope")]
    public string? PublishedScope { get; set; }
        
    /// <summary>
    /// The order in which products in the collection appear. Valid values: `alpha-asc`, `alpha-desc`, `best-selling`,
    /// `created`, `created-desc`, `manual`, `price-asc`, `price-desc`
    /// </summary>
    [JsonProperty("sort_order")]
    public string? SortOrder { get; set; }
        
    /// <summary>
    /// The suffix of the liquid template being used. For example, if the value is custom, then the collection is
    /// using the collection.custom.liquid template. If the value is null, then the collection is using the default collection.liquid.
    /// </summary>
    [JsonProperty("template_suffix")]
    public string? TemplateSuffix { get; set; }
        
    /// <summary>
    /// The name of the collection. (limit: 255 characters)
    /// </summary>
    [JsonProperty("title")]
    public string? Title { get; set; }
        
    /// <summary>
    /// The date and time (ISO 8601 format) when the collection was last modified.
    /// </summary>
    [JsonProperty("updated_at")]
    public DateTimeOffset? UpdatedAt { get; set; }
}