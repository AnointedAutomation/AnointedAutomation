// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify checkout sales channel line item.</summary>
public class CheckoutSalesChannelLineItem
{
    /// <summary>Gets or sets the applied discounts.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(19)]
    [JsonProperty("applied_discounts", Order = 19)]
    public IEnumerable<AppliedDiscount>? AppliedDiscounts { get; set; }

    /// <summary>Gets or sets the compare at price.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(13)]
    [JsonProperty("compare_at_price", Order = 13)]
    public decimal? CompareAtPrice { get; set; }

    /// <summary>Gets or sets the discount allocations.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(20)]
    [JsonProperty("discount_allocations", Order = 20)]
    public IEnumerable<DiscountAllocation>? DiscountAllocations { get; set; }

    /// <summary>Gets or sets the fulfillment service.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(18)]
    [JsonProperty("fulfillment_service", Order = 18)]
    public string? FulfillmentService { get; set; }

    /// <summary>Gets or sets the gift card.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(11)]
    [JsonProperty("gift_card", Order = 11)]
    public bool GiftCard { get; set; }

    /// <summary>Gets or sets the grams.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(17)]
    [JsonProperty("grams", Order = 17)]
    public long? Grams { get; set; }

    /// <summary>Gets or sets the ID.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("id", Order = 0)]
    public string? Id { get; set; }

    /// <summary>Gets or sets the image URL.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(8)]
    [JsonProperty("image_url", Order = 8)]
    public Uri? ImageUrl { get; set; }

    /// <summary>Gets or sets the key.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("key", Order = 1)]
    public string? Key { get; set; }

    /// <summary>Gets or sets the line price.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(14)]
    [JsonProperty("line_price", Order = 14)]
    public string? LinePrice { get; set; }

    /// <summary>Gets or sets the price.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(12)]
    [JsonProperty("price", Order = 12)]
    public string? Price { get; set; }

    /// <summary>Gets or sets the product ID.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("product_id", Order = 2)]
    public long? ProductId { get; set; }

    /// <summary>Gets or sets the properties.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(15)]
    [JsonProperty("properties", Order = 15)]
    public Dictionary<string, string>? Properties { get; set; }

    /// <summary>Gets or sets the quantity.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(16)]
    [JsonProperty("quantity", Order = 16)]
    public long Quantity { get; set; }

    /// <summary>Gets or sets the requires shipping.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(10)]
    [JsonProperty("requires_shipping", Order = 10)]
    public bool RequiresShipping { get; set; }

    /// <summary>Gets or sets the SKU.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(4)]
    [JsonProperty("sku", Order = 4)]
    public string? Sku { get; set; }

    /// <summary>Gets or sets the taxable.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(9)]
    [JsonProperty("taxable", Order = 9)]
    public bool Taxable { get; set; }

    /// <summary>Gets or sets the tax lines.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(21)]
    [JsonProperty("tax_lines", Order = 21)]
    public IEnumerable<TaxLine>? TaxLines { get; set; }

    /// <summary>Gets or sets the title.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(6)]
    [JsonProperty("title", Order = 6)]
    public string? Title { get; set; }

    /// <summary>Gets or sets the variant ID.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("variant_id", Order = 3)]
    public long VariantId { get; set; }

    /// <summary>Gets or sets the variant title.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(7)]
    [JsonProperty("variant_title", Order = 7)]
    public string? VariantTitle { get; set; }

    /// <summary>Gets or sets the vendor.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(5)]
    [JsonProperty("vendor", Order = 5)]
    public string? Vendor { get; set; }
}