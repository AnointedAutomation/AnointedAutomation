// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>
/// Represents a customer that should be purged from your database after receiving a GDPR webhook.
/// In some cases, a customer record contains only the customer's email address
/// </summary>
public class RedactedCustomer
{
    /// <summary>
    /// The customer's email address.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("email", Order = 1)]
    public string? Email { get; set; }

    /// <summary>
    /// The customer's id.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("id", Order = 0)]
    public long? Id { get; set; }

    /// <summary>
    /// The customer's phone number.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("phone", Order = 2)]
    public string? Phone { get; set; }
}