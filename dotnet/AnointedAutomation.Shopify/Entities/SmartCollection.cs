// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An entity representing a Shopify Smart Collection Object.
/// </summary>
public class SmartCollection : ShopifyObject
{
    /// <summary>
    /// The description of the smart collection, complete with HTML markup. Many templates display this on their smart collection page.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("body_html", Order = -1000)]
    public string? BodyHtml { get; set; }

    /// <summary>
    /// If false, products must match all of the rules to be included in the collection. If true, products can only match one of the rules.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("disjunctive", Order = -994)]
    public bool? Disjunctive { get; set; }

    /// <summary>
    /// A human-friendly unique string for the smart collection automatically generated from its title. This is used in shop themes by the Liquid templating language to refer to the smart collection. Limit of 255 characters.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("handle", Order = -999)]
    public string? Handle { get; set; }

    /// <summary>
    /// The collection image.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("image", Order = -998)]
    public SmartCollectionImage? Image { get; set; }

    /// <summary>
    /// Additional metadata about the <see cref="SmartCollection"/>. Note: This is not naturally returned with a <see cref="SmartCollection"/> response, as
    /// Shopify will not return <see cref="SmartCollection"/> metafields unless specified. Instead, you need to query metafields through the Shopify metafields API.
    /// Uses include: Creating, updating, and deserializing webhook bodies that include them.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("metafields", Order = -989)]
    public IEnumerable<MetaField>? Metafields { get; set; }

    /// <summary>
    /// This can have two different types of values, depending on whether the smart collection has been published (i.e., made visible to customers):
    /// If the smart collection is published, this value is the date and time when it was published.The API returns this value in ISO 8601 format.
    /// If the smart collection is hidden (i.e., not published), this value is null. Changing a smart collection's status from published to hidden changes its published_at property to null.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("published_at", Order = -997)]
    public DateTimeOffset? PublishedAt { get; set; }

    /// <summary>
    /// The sales channels in which the smart collection is visible. The only currently known value is 'global'.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("published_scope", Order = -996)]
    public string? PublishedScope { get; set; }

    /// <summary>
    /// The list of rules that define what products go into the smart collection.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("rules", Order = -995)]
    public IEnumerable<SmartCollectionRules>? Rules { get; set; }

    /// <summary>
    /// The order in which products in the smart collection appear. Known values are 'alpha-asc', 'alpha-desc', 'best-selling', 'created', 'created-desc', 'manual', 'price-asc', 'price-desc'.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("sort_order", Order = -993)]
    public string? SortOrder { get; set; }

    /// <summary>
    /// The suffix of the template you are using. By default, the original template is called product.liquid, without any suffix. Any additional templates will be: product.suffix.liquid.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("template_suffix", Order = -992)]
    public string? TemplateSuffix { get; set; }

    /// <summary>
    /// The name of the smart collection. Limit of 255 characters.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("title", Order = -991)]
    public string? Title { get; set; }

    /// <summary>
    /// The date and time when the smart collection was last modified. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("updated_at", Order = -990)]
    public DateTimeOffset? UpdatedAt { get; set; }
}