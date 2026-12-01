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
    /// <summary>Gets or sets the status.</summary>
    [JsonProperty("status")]
    public string? Status { get; set; }

    /// <summary>Gets or sets the date.</summary>
    [JsonProperty("date")]
    public DateTime? Date { get; set; }

    /// <summary>Gets or sets the currency.</summary>
    [JsonProperty("currency")]
    public string? Currency { get; set; }

    /// <summary>Gets or sets the amount.</summary>
    [JsonProperty("amount")]
    public decimal? Amount { get; set; }

    /// <summary>Gets or sets the summary.</summary>
    [JsonProperty("summary")]
    public ShopifyPaymentsPayoutSummary? Summary { get; set; }
}