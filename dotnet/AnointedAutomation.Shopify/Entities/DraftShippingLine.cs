// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify draft shipping line.</summary>
public class DraftShippingLine
{
    /// <summary>
    /// Whether this is a regular shipping line or custom shipping line.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("custom", Order = 0)]
    public bool? Custom { get; set; }

    /// <summary>
    /// The handle of the shipping rate which was selected and applied. Required for regular shipping lines.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("handle", Order = 1)]
    public string? Handle { get; set; }

    /// <summary>
    /// The price of the shipping method. Required for custom shipping lines.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("price", Order = 3)]
    public decimal? Price { get; set; }

    /// <summary>
    /// The title of the shipping method. Required for custom shipping lines. (maximum: 255 characters)
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("title", Order = 2)]
    public string? Title { get; set; }
}