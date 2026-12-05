// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify delivery method additional information.</summary>
public class DeliveryMethodAdditionalInformation
{
    /// <summary>
    /// instructions: The delivery instructions to follow when performing the delivery.
    /// </summary>
    [JsonProperty("instructions")]
    public string? Instructions { get; set; }

    /// <summary>
    /// The phone number to contact when performing the delivery.
    /// </summary>
    [JsonProperty("phone")]
    public string? Phone { get; set; }
}
