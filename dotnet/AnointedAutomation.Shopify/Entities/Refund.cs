// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify refund.</summary>
public class Refund : ShopifyObject
{
    /// <summary>
    /// The date and time when the refund was created.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("created_at", Order = -999)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// The three-letter code (ISO 4217 format) for the currency used for the refund. Note: Required whenever the shipping amount property is provided.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("currency", Order = -996)]
    public string? Currency { get; set; }

    /// <summary>
    /// An optional comment that explains a discrepancy between calculated and actual refund amounts.
    /// Used to populate the reason property of the resulting order adjustment object attached to the refund.
    /// </summary>
    /// <value>restock, damage, customer, and other.</value>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("discrepancy_reason", Order = -992)]
    public string? DiscrepancyReason { get; set; }

    /// <summary>
    /// A list of duties that have been returned as part of the refund.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-988)]
    [JsonProperty("duties", Order = -988)]
    public IEnumerable<RefundDuty>? Duties { get; set; }

    /// <summary>
    /// The optional note attached to a refund.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("note", Order = -993)]
    public string? Note { get; set; }

    ///<summary>
    /// Whether to send a refund notification to the customer
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("notify", Order = -998)]
    public bool? Notify { get; set; }

    /// <summary>
    /// The list of <see cref="RefundOrderAdjustment"/> objects
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("order_adjustments", Order = -995)]
    public IEnumerable<RefundOrderAdjustment>? OrderAdjustments { get; set; }

    /// <summary>
    /// The unique identifier of the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("order_id", Order = -1000)]
    public long? OrderId { get; set; }

    /// <summary>
    /// The date and time when the refund was imported.
    /// </summary>
    /// <remarks>
    /// This value can be set to dates in the past when importing from other systems. If no value is provided, it will be auto-generated.
    /// </remarks>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("processed_at", Order = -994)]
    public DateTimeOffset? ProcessedAt { get; set; }

    /// <summary>
    /// A list of refunded duties
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-987)]
    [JsonProperty("refund_duties", Order = -987)]
    public IEnumerable<RefundDutyType>? RefundDuties { get; set; }

    /// <summary>
    /// The list of <see cref="RefundLineItem"/> objects
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("refund_line_items", Order = -991)]
    public IEnumerable<RefundLineItem>? RefundLineItems { get; set; }

    /// <summary>
    /// Unique identifiers for the return.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-986)]
    [JsonProperty("return", Order = -986)]
    public Return? Return { get; set; }

    /// <summary>
    /// Specify how much shipping to refund.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("shipping", Order = -997)]
    public Shipping? Shipping { get; set; }

    /// <summary>
    /// The list of <see cref="Transaction"/> objects
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("transactions", Order = -990)]
    public IEnumerable<Transaction>? Transactions { get; set; }

    /// <summary>
    /// The unique identifier of the user who performed the refund.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("user_id", Order = -989)]
    public long? UserId { get; set; }
}

/// <summary>Represents a Shopify shipping.</summary>
public class Shipping
{
    /// <summary>
    /// Set a specific amount to refund for shipping. Takes precedence over full_refund.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("amount", Order = 1)]
    public decimal? Amount { get; set; }

    /// <summary>
    /// Whether to refund all remaining shipping.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("full_refund", Order = 0)]
    public bool? FullRefund { get; set; }

    /// <summary>
    /// The maximum amount that can be refunded
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("maximum_refundable", Order = 2)]
    public decimal? MaximumRefundable { get; set; }
}