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
    /// The amount refunded (it is negative and does not include tax).
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("amount", Order = -998)]
    public decimal? Amount { get; set; }

    /// <summary>
    /// The amount of the order adjustment in shop and presentment currencies.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("amount_set", Order = -994)]
    public PriceSet? AmountSet { get; set; }

    /// <summary>
    /// The type of adjustment. Values include "refund_discrepancy", "shipping_refund"
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("kind", Order = -996)]
    public string? Kind { get; set; }

    /// <summary>
    /// The unique identifier of the order
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("order_id", Order = -1000)]
    public long? OrderId { get; set; }

    /// <summary>
    /// Reason for the refund
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [Newtonsoft.Json.JsonProperty(Order = -995)]
    public string? Reason { get; set; }

    /// <summary>
    /// The unique identifier of the refund
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("refund_id", Order = -999)]
    public long? RefundId { get; set; }

    /// <summary>
    /// The tax amount refunded (negative).
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("tax_amount", Order = -997)]
    public decimal? TaxAmount { get; set; }

    /// <summary>
    /// The tax amount of the order adjustment in shop and presentment currencies.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("tax_amount_set", Order = -993)]
    public PriceSet? TaxAmountSet { get; set; }
}