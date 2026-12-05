// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify fulfillment international duties.</summary>
public class FulfillmentInternationalDuties
{
    /// <summary>
    /// The method of duties payment. Valid values:
    ///     DAP: Delivered at place.
    ///     DDP: Delivered duty paid.
    /// </summary>
    [JsonProperty("incoterm")]
    public string? Incoterm { get; set; }

}