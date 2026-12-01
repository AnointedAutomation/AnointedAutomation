// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify create payment.</summary>
public class CreatePayment
{
    /// <summary>Gets or sets the sales channel payment request details.</summary>
    [JsonProperty("request_details")]
    public SalesChannelPaymentRequestDetails? SalesChannelPaymentRequestDetails { get; set; }

    /// <summary>Gets or sets the amount.</summary>
    [JsonProperty("amount")]
    public string? Amount { get; set; }

    /// <summary>Gets or sets the session ID.</summary>
    [JsonProperty("session_id")]
    public string? SessionId { get; set; }

    /// <summary>Gets or sets the unique token.</summary>
    [JsonProperty("unique_token")]
    public string? UniqueToken { get; set; }
}