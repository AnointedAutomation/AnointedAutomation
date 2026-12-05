// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify prerequisite to entitlement purchase.</summary>
public class PrerequisiteToEntitlementPurchase
{
    /// <summary>Gets or sets the prerequisite amount.</summary>
    [JsonProperty("prerequisite_amount")]
    public string? PrerequisiteAmount { get; set; }
}