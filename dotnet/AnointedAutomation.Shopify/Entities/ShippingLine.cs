// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System.Collections.Generic;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify shipping line.</summary>
public class ShippingLine : ShopifyObject
{
    /// <summary>
    /// The carrier provided identifier.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("carrier_identifier", Order = -1000)]
    public string? CarrierIdentifier { get; set; }

    /// <summary>
    /// A reference to the shipping method.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("code", Order = -999)]
    public string? Code { get; set; }

    /// <summary>
    /// An ordered list of amounts allocated by discount applications. Each discount allocation is associated to a particular discount application.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("discount_allocations", Order = -994)]
    public IEnumerable<DiscountAllocation>? DiscountAllocations { get; set; }

    /// <summary>
    /// The discounted price of this shipping method.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("discounted_price", Order = -995)]
    public decimal? DiscountedPrice { get; set; }

    /// <summary>
    /// The price of the shipping method in both shop and presentment currencies after line-level discounts have been applied.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("discounted_price_set", Order = -989)]
    public PriceSet? DiscountedPriceSet { get; set; }

    /// <summary>
    /// Whether the shipping line has been removed from the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("is_removed", Order = -998)]
    public bool? IsRemoved { get; set; }

    /// <summary>
    /// The phone number used for the shipment.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("phone", Order = -997)]
    public string? Phone { get; set; }

    /// <summary>
    /// The price of this shipping method.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("price", Order = -996)]
    public decimal? Price { get; set; }

    /// <summary>
    /// The price of the shipping method in shop and presentment currencies.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("price_set", Order = -990)]
    public PriceSet? PriceSet { get; set; }

    /// <summary>
    /// The source of the shipping method.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("source", Order = -993)]
    public string? Source { get; set; }

    /// <summary>
    /// A list of <see cref="TaxLine"/> objects, each of which details the taxes applicable to this <see cref="ShippingLine"/>.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("tax_lines", Order = -991)]
    public IEnumerable<TaxLine>? TaxLines { get; set; }

    /// <summary>
    /// The title of the shipping method.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("title", Order = -992)]
    public string? Title { get; set; }
}