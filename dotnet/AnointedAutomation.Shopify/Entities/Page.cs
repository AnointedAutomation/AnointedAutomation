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
public class Page : ShopifyObject
{
    /// <summary>
    /// The content of the page, complete with HTML formatting.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("body_html", Order = -999)]
    public string? BodyHtml { get; set; }

    /// <summary>
    /// The date and time when the page was created. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("created_at", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -998)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// A human-friendly unique string for the page automatically generated from its title.
    /// They are used by the Liquid templating language to refer to objects.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("handle", Order = -995)]
    public string? Handle { get; set; }

    /// <summary>
    /// Additional metadata about the <see cref="Page"/>. Note: This is not naturally returned with a <see cref="Page"/> response, as
    /// Shopify will not return <see cref="Page"/> metafields unless specified. Instead, you need to query metafields through the Shopify metafields API.
    /// Uses include: Creating, updating, and deserializing webhook bodies that include them.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("metafields", Order = -993)]
    public IEnumerable<MetaField>? Metafields { get; set; }

    /// <summary>
    /// The date and time when the page was published. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("published_at", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -996)]
    public DateTimeOffset? PublishedAt { get; set; }

    /// <summary>
    /// The suffix of the liquid template being used.
    /// By default, the original template is called product.liquid, without any suffix.
    /// Any additional templates will be: product.suffix.liquid.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("template_suffix", Order = -994)]
    public string? TemplateSuffix { get; set; }

    /// <summary>
    /// The name of the page.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("title", Order = -1000)]
    public string? Title { get; set; }

    /// <summary>
    /// The date and time when the page was last modified. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("updated_at", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -997)]
    public DateTimeOffset? UpdatedAt { get; set; }
}