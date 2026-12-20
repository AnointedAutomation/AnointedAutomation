// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify applied discount.</summary>
public class AppliedDiscount
{
    /// <summary>
    /// The applied amount of the discount, based on the setting of value_type.
    /// When ValueType is set to fixed_amount discount amount = quantity * value
    /// When ValueType is set to percentage discount amount = floor(price * quantity * value) / 100
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(4)]
    [JsonProperty("amount", Order = 4)]
    public decimal? Amount { get; set; }

    /// <summary>
    /// Reason for the discount.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("description", Order = 1)]
    public string? Description { get; set; }

    /// <summary>
    /// Title of the discount.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("title", Order = 0)]
    public string? Title { get; set; }

    /// <summary>
    /// he value of the discount. If the type of the discount is fixed_amount, then this is a fixed dollar amount. If the type is percentage, then this is the percentage.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("value", Order = 2)]
    public string? Value { get; set; }

    /// <summary>
    /// The type of discount. Known values are "percentage" and "fixed_amount".
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("value_type", Order = 3)]
    public string? ValueType { get; set; }
}