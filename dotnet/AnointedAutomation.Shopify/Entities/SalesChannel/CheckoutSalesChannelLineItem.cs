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
    /// <summary>Gets or sets the ID.</summary>
    [JsonProperty("id")]
    public string? Id { get; set; }

    /// <summary>Gets or sets the key.</summary>
    [JsonProperty("key")]
    public string? Key { get; set; }

    /// <summary>Gets or sets the product ID.</summary>
    [JsonProperty("product_id")]
    public long? ProductId { get; set; }

    /// <summary>Gets or sets the variant ID.</summary>
    [JsonProperty("variant_id")]
    public long VariantId { get; set; }

    /// <summary>Gets or sets the SKU.</summary>
    [JsonProperty("sku")]
    public string? Sku { get; set; }

    /// <summary>Gets or sets the vendor.</summary>
    [JsonProperty("vendor")]
    public string? Vendor { get; set; }

    /// <summary>Gets or sets the title.</summary>
    [JsonProperty("title")]
    public string? Title { get; set; }

    /// <summary>Gets or sets the variant title.</summary>
    [JsonProperty("variant_title")]
    public string? VariantTitle { get; set; }

    /// <summary>Gets or sets the image URL.</summary>
    [JsonProperty("image_url")]
    public Uri? ImageUrl { get; set; }

    /// <summary>Gets or sets the taxable.</summary>
    [JsonProperty("taxable")]
    public bool Taxable { get; set; }

    /// <summary>Gets or sets the requires shipping.</summary>
    [JsonProperty("requires_shipping")]
    public bool RequiresShipping { get; set; }

    /// <summary>Gets or sets the gift card.</summary>
    [JsonProperty("gift_card")]
    public bool GiftCard { get; set; }

    /// <summary>Gets or sets the price.</summary>
    [JsonProperty("price")]
    public string? Price { get; set; }

    /// <summary>Gets or sets the compare at price.</summary>
    [JsonProperty("compare_at_price")]
    public decimal? CompareAtPrice { get; set; }

    /// <summary>Gets or sets the line price.</summary>
    [JsonProperty("line_price")]
    public string? LinePrice { get; set; }

    /// <summary>Gets or sets the properties.</summary>
    [JsonProperty("properties")]
    public Dictionary<string, string>? Properties { get; set; }

    /// <summary>Gets or sets the quantity.</summary>
    [JsonProperty("quantity")]
    public long Quantity { get; set; }

    /// <summary>Gets or sets the grams.</summary>
    [JsonProperty("grams")]
    public long? Grams { get; set; }

    /// <summary>Gets or sets the fulfillment service.</summary>
    [JsonProperty("fulfillment_service")]
    public string? FulfillmentService { get; set; }

    /// <summary>Gets or sets the applied discounts.</summary>
    [JsonProperty("applied_discounts")]
    public IEnumerable<AppliedDiscount>? AppliedDiscounts { get; set; }

    /// <summary>Gets or sets the discount allocations.</summary>
    [JsonProperty("discount_allocations")]
    public IEnumerable<DiscountAllocation>? DiscountAllocations { get; set; }

    /// <summary>Gets or sets the tax lines.</summary>
    [JsonProperty("tax_lines")]
    public IEnumerable<TaxLine>? TaxLines { get; set; }
}