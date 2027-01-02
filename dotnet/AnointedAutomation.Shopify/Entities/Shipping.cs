// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace AnointedAutomation.Shopify;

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
