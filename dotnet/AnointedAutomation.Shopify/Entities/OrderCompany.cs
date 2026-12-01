// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing a company and its location
/// </summary>
public class OrderCompany
{
    /// <summary>Gets or sets the ID.</summary>
    [JsonProperty("id")]
    public long? Id { get; set; }

    /// <summary>Gets or sets the location ID.</summary>
    [JsonProperty("location_id")]
    public long? LocationId { get; set; }
}