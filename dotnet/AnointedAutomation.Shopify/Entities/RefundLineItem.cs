// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify refund line item.</summary>
public class RefundLineItem : ShopifyObject
{
    /// <summary>
    /// The single <see cref="AnointedAutomation.Shopify.LineItem"/> being returned.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("line_item", Order = -1000)]
    public LineItem? LineItem { get; set; }

    /// <summary>
    /// The unique identifier of the refund line item.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("line_item_id", Order = -999)]
    public long? LineItemId { get; set; }

    /// <summary>
    /// The unique identifier of the location where the items will be restocked.
    /// Required when restock_type has the value return or cancel.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("location_id", Order = -992)]
    public long? LocationId { get; set; }

    /// <summary>
    /// The quantity of the associated line item that was returned.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("quantity", Order = -998)]
    public int? Quantity { get; set; }

    /// <summary>
    /// How this refund line item affects inventory levels.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("restock_type", Order = -993)]
    public string? RestockType { get; set; }

    /// <summary>
    /// Item subtotal
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("subtotal", Order = -996)]
    public decimal? SubTotal { get; set; }

    /// <summary>
    /// The subtotal of the refund line item in shop and presentment currencies.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("subtotal_set", Order = -995)]
    public PriceSet? SubTotalTaxSet { get; set; }

    /// <summary>
    /// Tax amount refunded
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("total_tax", Order = -997)]
    public decimal? TotalTax { get; set; }

    /// <summary>
    /// The total tax of the line item in shop and presentment currencies.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("total_tax_set", Order = -994)]
    public PriceSet? TotalTaxSet { get; set; }
}