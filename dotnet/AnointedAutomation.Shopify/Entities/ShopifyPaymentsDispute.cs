// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing a Shopify payments dispute.
/// </summary>
public class ShopifyPaymentsDispute : ShopifyObject
{
    /// <summary>Gets or sets the amount.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("amount", Order = -997)]
    public decimal? Amount { get; set; }

    /// <summary>Gets or sets the currency.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("currency", Order = -998)]
    public string? Currency { get; set; }

    /// <summary>Gets or sets the evidence due by.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("evidence_due_by", Order = -993)]
    public DateTimeOffset? EvidenceDueBy { get; set; }

    /// <summary>Gets or sets the evidence sent on.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("evidence_sent_on", Order = -991)]
    public DateTimeOffset? EvidenceSentOn { get; set; }

    /// <summary>Gets or sets the finalized on.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("finalized_on", Order = -990)]
    public DateTimeOffset? FinalizedOn { get; set; }

    /// <summary>Gets or sets the initiated at.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("initiated_at", Order = -992)]
    public DateTimeOffset? InitiatedAt { get; set; }

    /// <summary>Gets or sets the network reason code.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("network_reason_code", Order = -995)]
    public string? NetworkReasonCode { get; set; }

    /// <summary>Gets or sets the order ID.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("order_id", Order = -1000)]
    public long? OrderId { get; set; }

    /// <summary>Gets or sets the reason.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("reason", Order = -996)]
    public string? Reason { get; set; }

    /// <summary>Gets or sets the status.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("status", Order = -994)]
    public string? Status { get; set; }

    /// <summary>Gets or sets the type.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("type", Order = -999)]
    public string? Type { get; set; }


}