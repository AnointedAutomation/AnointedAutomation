// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify tax line.</summary>
public class TaxLine
{
    /// <summary>
    /// Whether the channel that submitted the tax line is responsible for remitting it.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("channel_liable", Order = 0)]
    public bool? ChannelLiable { get; set; }

    /// <summary>
    /// The amount of tax to be charged.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("price", Order = 1)]
    public decimal? Price { get; set; }

    /// <summary>
    /// The amount added to the order for this tax in shop and presentment currencies.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(6)]
    [JsonProperty("price_set", Order = 6)]
    public PriceSet? PriceSet { get; set; }

    /// <summary>
    /// The rate of tax to be applied.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("rate", Order = 2)]
    public decimal? Rate { get; set; }

    /// <summary>
    /// The proportion of the line item price represented by the tax, expressed as a percentage.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("ratePercentage", Order = 3)]
    public decimal? RatePercentage { get; set; }

    /// <summary>
    /// The origin of the tax.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(4)]
    [JsonProperty("source", Order = 4)]
    public string? Source { get; set; }

    /// <summary>
    /// The name of the tax.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(5)]
    [JsonProperty("title", Order = 5)]
    public string? Title { get; set; }
}
