// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify customer SMS marketing consent.</summary>
public class CustomerSmsMarketingConsent
{
    /// <summary>
    /// The source for whether the customer has consented to receive marketing material by SMS.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("consent_collected_from", Order = 3)]
    public string? ConsentCollectedFrom { get; set; }

    /// <summary>
    /// The date and time at which the customer consented to receive marketing material by SMS.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("consent_updated_at", Order = 2)]
    public DateTimeOffset? ConsentUpdatedAt { get; set; }

    /// <summary>
    /// The marketing subscription opt-in level, as described by the M3AAWG best practices guidelines, that the customer gave when they consented to receive marketing material by SMS.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("opt_in_level", Order = 1)]
    public string? OptInLevel { get; set; }

    /// <summary>
    /// The current SMS marketing state for the customer.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("state", Order = 0)]
    public string? State { get; set; }
}