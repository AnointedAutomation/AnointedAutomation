// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify create payment.</summary>
public class CreatePayment
{
    /// <summary>Gets or sets the amount.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("amount", Order = 1)]
    public string? Amount { get; set; }

    /// <summary>Gets or sets the sales channel payment request details.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("request_details", Order = 0)]
    public SalesChannelPaymentRequestDetails? SalesChannelPaymentRequestDetails { get; set; }

    /// <summary>Gets or sets the session ID.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("session_id", Order = 2)]
    public string? SessionId { get; set; }

    /// <summary>Gets or sets the unique token.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("unique_token", Order = 3)]
    public string? UniqueToken { get; set; }
}