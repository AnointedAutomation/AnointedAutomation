// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify price rule discount code.</summary>
public class PriceRuleDiscountCode : ShopifyObject
{
    /// <summary>
    /// The discount code.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("code", Order = -1000)]
    public string? Code { get; set; }

    /// <summary>
    /// The date and time when the discount code was created. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("created_at", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -997)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// Unique numeric identifier for the price rule.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("price_rule_id", Order = -999)]
    public long? PriceRuleId { get; set; }

    /// <summary>
    /// The date and time when the discount code was last modified. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("updated_at", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -996)]
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>
    /// Number of times the discount code has been redeemed.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("usage_count", Order = -998)]
    public int? UsageCount { get; set; }

}