// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing a Shopify payments payout.
/// </summary>
public class ShopifyPaymentsPayout : ShopifyObject
{
    /// <summary>Gets or sets the amount.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("amount", Order = -997)]
    public decimal? Amount { get; set; }

    /// <summary>Gets or sets the currency.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("currency", Order = -998)]
    public string? Currency { get; set; }

    /// <summary>Gets or sets the date.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("date", Order = -999)]
    public DateTime? Date { get; set; }

    /// <summary>Gets or sets the status.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("status", Order = -1000)]
    public string? Status { get; set; }

    /// <summary>Gets or sets the summary.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("summary", Order = -996)]
    public ShopifyPaymentsPayoutSummary? Summary { get; set; }
}