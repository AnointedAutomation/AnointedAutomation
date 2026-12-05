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
    /// <summary>Gets or sets the order ID.</summary>
    [JsonProperty("order_id")]
    public long? OrderId { get; set; }

    /// <summary>Gets or sets the type.</summary>
    [JsonProperty("type")]
    public string? Type { get; set; }

    /// <summary>Gets or sets the currency.</summary>
    [JsonProperty("currency")]
    public string? Currency { get; set; }

    /// <summary>Gets or sets the amount.</summary>
    [JsonProperty("amount")]
    public decimal? Amount { get; set; }

    /// <summary>Gets or sets the reason.</summary>
    [JsonProperty("reason")]
    public string? Reason { get; set; }

    /// <summary>Gets or sets the network reason code.</summary>
    [JsonProperty("network_reason_code")]
    public string? NetworkReasonCode { get; set; }

    /// <summary>Gets or sets the status.</summary>
    [JsonProperty("status")]
    public string? Status { get; set; }

    /// <summary>Gets or sets the evidence due by.</summary>
    [JsonProperty("evidence_due_by")]
    public DateTimeOffset? EvidenceDueBy { get; set; }

    /// <summary>Gets or sets the initiated at.</summary>
    [JsonProperty("initiated_at")]
    public DateTimeOffset? InitiatedAt { get; set; }

    /// <summary>Gets or sets the evidence sent on.</summary>
    [JsonProperty("evidence_sent_on")]
    public DateTimeOffset? EvidenceSentOn { get; set; }

    /// <summary>Gets or sets the finalized on.</summary>
    [JsonProperty("finalized_on")]
    public DateTimeOffset? FinalizedOn { get; set; }


}