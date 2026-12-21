// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify checkout line item applied discount.</summary>
public class CheckoutLineItemAppliedDiscount
{
    /// The amount that is deducted from payment_due in presentment currency.
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("amount", Order = 0)]
    public decimal? Amount { get; set; }

    /// Whether this discount code can be applied to the checkout.
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("applicable", Order = 3)]
    public bool? Applicable { get; set; }

    /// Describes how the discount was applied to the checkout. Possible values:
    /// <list>
    /// <item>automatic: The discount was applied automatically.</item>
    /// <item>discount_code: The merchant or customer entered a discount code.</item>
    /// <item>manual: The discount was applied manually by the merchant or an app.</item>
    /// <item>script: The discount was applied by a Shopify Script.</item>
    /// </list>
    [System.Text.Json.Serialization.JsonPropertyOrder(4)]
    [JsonProperty("application_type", Order = 4)]
    public string? ApplicationType { get; set; }

    /// Reason for the discount.
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("description", Order = 2)]
    public string? Description { get; set; }

    /// The reason why the discount is not applicable, if the discount cannot be applied to the checkout.
    [System.Text.Json.Serialization.JsonPropertyOrder(5)]
    [JsonProperty("non_applicable_reason", Order = 5)]
    public string? NonApplicableReason { get; set; }

    /// Title of the discount.
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("title", Order = 1)]
    public string? Title { get; set; }

    /// The value that was used to calculate the final applied discount amount.
    [System.Text.Json.Serialization.JsonPropertyOrder(6)]
    [JsonProperty("value", Order = 6)]
    public string? Value { get; set; }

    /// The type of value that was used to calculate the final applied discount amount. Valid values: `fixed_amount` and `percentage`.
    [System.Text.Json.Serialization.JsonPropertyOrder(7)]
    [JsonProperty("value_type", Order = 7)]
    public string? ValueType { get; set; }
}
