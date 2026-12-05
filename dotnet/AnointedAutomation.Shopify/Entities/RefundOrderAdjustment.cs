// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify refund order adjustment.</summary>
public class RefundOrderAdjustment : ShopifyObject
{
    /// <summary>
    /// The unique identifier of the order
    /// </summary>
    [JsonProperty("order_id")]
    public long? OrderId { get; set; }

    /// <summary>
    /// The unique identifier of the refund
    /// </summary>
    [JsonProperty("refund_id")]
    public long? RefundId { get; set; }

    /// <summary>
    /// The amount refunded (it is negative and does not include tax).
    /// </summary>
    [JsonProperty("amount")]
    public decimal? Amount { get; set; }

    /// <summary>
    /// The tax amount refunded (negative).
    /// </summary>
    [JsonProperty("tax_amount")]
    public decimal? TaxAmount { get; set; }

    /// <summary>
    /// The type of adjustment. Values include "refund_discrepancy", "shipping_refund"
    /// </summary>
    [JsonProperty("kind")]
    public string? Kind { get; set; }

    /// <summary>
    /// Reason for the refund
    /// </summary>
    public string? Reason { get; set; }

    /// <summary>
    /// The amount of the order adjustment in shop and presentment currencies.
    /// </summary>
    [JsonProperty("amount_set")]
    public PriceSet? AmountSet { get; set; }

    /// <summary>
    /// The tax amount of the order adjustment in shop and presentment currencies.
    /// </summary>
    [JsonProperty("tax_amount_set")]
    public PriceSet? TaxAmountSet { get; set; }
}