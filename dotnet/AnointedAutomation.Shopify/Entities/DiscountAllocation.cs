// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify discount allocation.</summary>
public class DiscountAllocation
{
    /// <summary>
    /// The discount amount allocated to the line (not sure why it is a string)
    /// </summary>
    [JsonProperty("amount")]
    public string? Amount { get; set; }

    /// <summary>
    /// The index of the associated discount application in the order's discount_applications list.
    /// </summary>
    [JsonProperty("discount_application_index")]
    public long DiscountApplicationIndex { get; set; }

    /// <summary>
    /// The discount amount allocated to the line item in shop and presentment currencies.
    /// </summary>
    [JsonProperty("amount_set")]
    public PriceSet? AmountSet { get; set; }
}