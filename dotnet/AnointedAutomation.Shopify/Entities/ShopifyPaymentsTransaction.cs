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
    /// <summary>Gets or sets the amount.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("amount", Order = -995)]
    public decimal? Amount { get; set; }

    /// <summary>Gets or sets the currency.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("currency", Order = -996)]
    public string? Currency { get; set; }

    /// <summary>Gets or sets the fee.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("fee", Order = -994)]
    public decimal? Fee { get; set; }

    /// <summary>Gets or sets the net.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("net", Order = -993)]
    public decimal? Net { get; set; }

    /// <summary>Gets or sets the payout ID.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("payout_id", Order = -998)]
    public long? PayoutId { get; set; }

    /// <summary>Gets or sets the payout status.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("payout_status", Order = -997)]
    public string? PayoutStatus { get; set; }

    /// <summary>Gets or sets the processed at.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-988)]
    [JsonProperty("processed_at", Order = -988)]
    public DateTimeOffset? ProcessedAt { get; set; }

    /// <summary>Gets or sets the source ID.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("source_id", Order = -992)]
    public long? SourceId { get; set; }

    /// <summary>Gets or sets the source order ID.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("source_order_id", Order = -989)]
    public long? SourceOrderId { get; set; }

    /// <summary>Gets or sets the source order transaction ID.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("source_order_transaction_id", Order = -990)]
    public long? SourceOrderTransactionId { get; set; }

    /// <summary>Gets or sets the source type.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("source_type", Order = -991)]
    public string? SourceType { get; set; }

    /// <summary>Gets or sets the test.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("test", Order = -999)]
    public bool Test { get; set; }

    /// <summary>Gets or sets the type.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("type", Order = -1000)]
    public string? Type { get; set; }


}