// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify discount application.</summary>
public class DiscountApplication
{
    /// <summary>
    /// The method by which the discount application value has been allocated to entitled lines. Valid values:
    /// across: The value is spread across all entitled lines.
    /// each: The value is applied onto every entitled line.
    /// one: The value is applied onto a single line.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(6)]
    [JsonProperty("allocation_method", Order = 6)]
    public string? AllocationMethod { get; set; }

    /// <summary>
    /// The discount code that was used to apply the discount. Available only for discount code applications.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("code", Order = 1)]
    public string? Code { get; set; }

    /// <summary>
    /// The description of the discount application, as defined by the merchant or the Shopify Script. Available only for manual and script discount applications.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("description", Order = 3)]
    public string? Description { get; set; }

    /// <summary>
    /// The lines on the order, of the type defined by target_type, that the discount is allocated over. Valid values:
    /// all: The discount is allocated onto all lines,
    /// entitled: The discount is allocated only onto lines it is entitled for.
    /// explicit: The discount is allocated onto explicitly selected lines.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(7)]
    [JsonProperty("target_selection", Order = 7)]
    public string? TargetSelection { get; set; }

    /// <summary>
    /// The type of line on the order that the discount is applicable on. Valid values:
    /// line_item: The discount applies to line items.
    /// shipping_line: The discount applies to shipping lines.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(8)]
    [JsonProperty("target_type", Order = 8)]
    public string? TargetType { get; set; }

    /// <summary>
    /// The title of the discount application, as defined by the merchant. Available only for manual discount applications.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("title", Order = 2)]
    public string? Title { get; set; }

    /// <summary>
    /// The discount application type. Valid values:
    /// manual: The discount was manually applied by the merchant(for example, by using an app or creating a draft order).
    /// script: The discount was applied by a Shopify Script.
    /// discount_code: The discount was applied by a discount code.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("type", Order = 0)]
    public string? Type { get; set; }

    /// <summary>
    /// The value of the discount application as a decimal. This represents the intention of the discount application.
    /// For example, if the intent was to apply a 20% discount, then the value will be 20.0.
    /// If the intent was to apply a $15 discount, then the value will be 15.0.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(4)]
    [JsonProperty("value", Order = 4)]
    public string? Value { get; set; }

    /// <summary>
    /// The type of the value. Valid values:
    /// fixed_amount: A fixed amount discount value in the currency of the order.
    /// percentage: A percentage discount value.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(5)]
    [JsonProperty("value_type", Order = 5)]
    public string? ValueType { get; set; }
}