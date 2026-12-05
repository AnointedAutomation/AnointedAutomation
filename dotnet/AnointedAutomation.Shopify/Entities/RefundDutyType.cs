// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify refund duty type.</summary>
public class RefundDutyType
{
    /// <summary>Gets or sets the duty ID.</summary>
    [JsonProperty("duty_id")]
    public long? DutyId { get; set; }

    /// <summary>Gets or sets the refund type.</summary>
    [JsonProperty("refund_type")]
    public string? RefundType { get; set; }
}