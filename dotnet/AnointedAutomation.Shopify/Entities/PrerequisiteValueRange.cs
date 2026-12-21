// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify prerequisite value range.</summary>
public class PrerequisiteValueRange
{
    /// <summary>Gets or sets the greater than or equal to.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("greater_than_or_equal_to", Order = 1)]
    public decimal? GreaterThanOrEqualTo { get; set; }

    /// <summary>Gets or sets the less than or equal to.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("less_than_or_equal_to", Order = 0)]
    public decimal? LessThanOrEqualTo { get; set; }
}