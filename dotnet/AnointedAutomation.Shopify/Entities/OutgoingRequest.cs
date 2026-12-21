// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify outgoing request.</summary>
public class OutgoingRequest
{
    /// <summary>
    /// The kind of request. Known valid values: "fulfillment_request", "cancellation_request", or "legacy_fulfill_request".
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("kind", Order = 3)]
    public string? Kind { get; set; }

    /// <summary>
    /// The message returned by the merchant, if any.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("message", Order = 0)]
    public string? Message { get; set; }

    /// <summary>
    /// The request options returned by the merchant, if any.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("request_options", Order = 1)]
    public OutgoingFulfillmentRequestOptions? RequestOptions { get; set; }

    /// <summary>Gets or sets the sent at.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("sent_at", Order = 2)]
    public DateTimeOffset? SentAt { get; set; }
}