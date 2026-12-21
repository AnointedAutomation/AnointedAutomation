// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify draft line item.</summary>
public class DraftLineItem : LineItem
{
    /// <summary>
    /// Discount which will be applied to the line item or the overall order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1999)]
    [JsonProperty("applied_discount", Order = -1999)]
    public AppliedDiscount? AppliedDiscount { get; set; }

    /// <summary>
    ///  Indicates if this is a product variant line item, or a custom line item. If set to true indicates a custom line item. If set to false indicates a product variant line item. This is a read only field.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-2000)]
    [JsonProperty("custom", Order = -2000)]
    public bool? Custom { get; set; }
}