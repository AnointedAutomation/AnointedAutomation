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
    [JsonProperty("code")]
    public string? Code { get; set; }

    /// <summary>
    /// Unique numeric identifier for the price rule.
    /// </summary>
    [JsonProperty("price_rule_id")]
    public long? PriceRuleId { get; set; }

    /// <summary>
    /// Number of times the discount code has been redeemed.
    /// </summary>
    [JsonProperty("usage_count")]
    public int? UsageCount { get; set; }

    /// <summary>
    /// The date and time when the discount code was created. The API returns this value in ISO 8601 format.
    /// </summary>
    [JsonProperty("created_at", DefaultValueHandling = DefaultValueHandling.Ignore)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// The date and time when the discount code was last modified. The API returns this value in ISO 8601 format.
    /// </summary>
    [JsonProperty("updated_at", DefaultValueHandling = DefaultValueHandling.Ignore)]
    public DateTimeOffset? UpdatedAt { get; set; }

}