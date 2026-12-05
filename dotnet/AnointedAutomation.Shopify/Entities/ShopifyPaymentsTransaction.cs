// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing a Shopify payments transction.
/// </summary>
public class ShopifyPaymentsTransaction : ShopifyObject
{
    /// <summary>Gets or sets the type.</summary>
    [JsonProperty("type")]
    public string? Type { get; set; }

    /// <summary>Gets or sets the test.</summary>
    [JsonProperty("test")]
    public bool Test { get; set; }

    /// <summary>Gets or sets the payout ID.</summary>
    [JsonProperty("payout_id")]
    public long? PayoutId { get; set; }

    /// <summary>Gets or sets the payout status.</summary>
    [JsonProperty("payout_status")]
    public string? PayoutStatus { get; set; }

    /// <summary>Gets or sets the currency.</summary>
    [JsonProperty("currency")]
    public string? Currency { get; set; }

    /// <summary>Gets or sets the amount.</summary>
    [JsonProperty("amount")]
    public decimal? Amount { get; set; }

    /// <summary>Gets or sets the fee.</summary>
    [JsonProperty("fee")]
    public decimal? Fee { get; set; }

    /// <summary>Gets or sets the net.</summary>
    [JsonProperty("net")]
    public decimal? Net { get; set; }

    /// <summary>Gets or sets the source ID.</summary>
    [JsonProperty("source_id")]
    public long? SourceId { get; set; }

    /// <summary>Gets or sets the source type.</summary>
    [JsonProperty("source_type")]
    public string? SourceType { get; set; }

    /// <summary>Gets or sets the source order transaction ID.</summary>
    [JsonProperty("source_order_transaction_id")]
    public long? SourceOrderTransactionId { get; set; }

    /// <summary>Gets or sets the source order ID.</summary>
    [JsonProperty("source_order_id")]
    public long? SourceOrderId { get; set; }

    /// <summary>Gets or sets the processed at.</summary>
    [JsonProperty("processed_at")]
    public DateTimeOffset? ProcessedAt { get; set; }


}