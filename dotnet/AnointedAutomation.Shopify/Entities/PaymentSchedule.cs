// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify payment schedule.</summary>
public class PaymentSchedule
{
    /// <summary>
    /// The amount that is owed according to the payment terms.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("amount", Order = 0)]
    public decimal? amount { get; set; }

    /// <summary>
    /// The date and time when the purchase is completed. Returns null initially and updates when the payment is captured
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(4)]
    [JsonProperty("completed_at", Order = 4)]
    public DateTimeOffset? CompletedAt { get; set; }

    /// <summary>
    /// The presentment currency for the payment
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("currency", Order = 1)]
    public string? Currency { get; set; }

    /// <summary>
    /// The date and time when the payment is due. Calculated based on issued_at and due_in_days or a customized fixed date if the type is fixed.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("due_at", Order = 3)]
    public DateTimeOffset? DueAt { get; set; }

    /// <summary>
    /// The name of the payment method gateway.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(5)]
    [JsonProperty("expected_payment_method", Order = 5)]
    public string? ExpectedPaymentMethod { get; set; }

    /// <summary>
    /// The date and time when the payment terms were initiated
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("issued_at", Order = 2)]
    public DateTimeOffset? IssuedAt { get; set; }
}