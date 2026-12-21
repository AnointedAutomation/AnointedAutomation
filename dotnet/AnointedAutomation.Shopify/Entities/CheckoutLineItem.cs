// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System.Collections.Generic;
using AnointedAutomation.Shopify.Converters;
using AnointedAutomation.Serialization.Newtonsoft;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify checkout line item.</summary>
public class CheckoutLineItem
{
    /// <summary>Gets or sets the admin graph qlapi ID.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("admin_graphql_api_id", Order = 1)]
    public string? AdminGraphQLAPIId { get; set; }

    /// <summary>
    /// A list of the discounts applied to the line item.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(25)]
    [JsonProperty("applied_discounts", Order = 25)]
    public ICollection<CheckoutLineItemAppliedDiscount>? AppliedDiscounts { get; set; }

    /// <summary>
    /// A list of attributed staffs for this line item
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(35)]
    [JsonProperty("attributed_staffs", Order = 35)]
    public IEnumerable<LineItemAttributedStaff>? AttributedStaffs { get; set; }

    /// <summary>
    /// An ordered list of amounts allocated by discount applications. Each discount allocation is associated to a particular discount application.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(26)]
    [JsonProperty("discount_allocations", Order = 26)]
    public IEnumerable<DiscountAllocation>? DiscountAllocations { get; set; }


    /// <summary>
    /// A list of duty objects, each containing information about a duty on the line item
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(33)]
    [JsonProperty("duties", Order = 33)]
    public IEnumerable<LineItemDuty>? Duties { get; set; }

    /// <summary>
    /// The amount available to fulfill. This is the quantity - max(refunded_quantity, fulfilled_quantity) - pending_fulfilled_quantity.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("fulfillable_quantity", Order = 2)]
    public int? FulfillableQuantity { get; set; }

    /// <summary>
    /// A unique identifier for a quantity of items within a single fulfillment. An order can have multiple fulfillment line items.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(34)]
    [JsonProperty("fulfillment_line_item_id", Order = 34)]
    public long? FulfillmentLineItemId { get; set; }

    /// <summary>
    /// Service provider who is doing the fulfillment. Valid values are either "manual" or the name of the provider. eg: "amazon", "shipwire", etc.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("fulfillment_service", Order = 3)]
    public string? FulfillmentService { get; set; }

    /// <summary>
    /// The fulfillment status of this line item. Known values are 'fulfilled', 'null' and 'partial'.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(4)]
    [JsonProperty("fulfillment_status", Order = 4)]
    public string? FulfillmentStatus { get; set; }

    /// <summary>
    /// States whether the order used a gift card.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(17)]
    [JsonProperty("gift_card", Order = 17)]
    public bool? GiftCard { get; set; }

    /// <summary>
    /// The weight of the item in grams.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(5)]
    [JsonProperty("grams", Order = 5)]
    public long? Grams { get; set; }

    /// The line item's ID.
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("id", Order = 0)]
    public string? Id { get; set; }

    /// <summary>
    /// The key for the line item.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(36)]
    [JsonProperty("key", Order = 36)]
    public string? Key { get; set; }

    /// <summary>
    /// The line price of the item, based on price multiplied by quantity.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(6)]
    [JsonProperty("line_price", Order = 6)]
    public decimal? LinePrice { get; set; }

    /// <summary>
    /// The name of the product variant.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(15)]
    [JsonProperty("name", Order = 15)]
    public string? Name { get; set; }

    /// <summary>
    /// The unique numeric identifier for the product in the fulfillment. Can be null if the original product associated with the order is deleted at a later date
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(37)]
    [JsonProperty("origin_location_id", Order = 37)]
    public long? OriginLocationId { get; set; }

    /// <summary>
    /// The price per item, excluding taxes and excluding discounts.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(31)]
    [JsonProperty("pre_tax_price", Order = 31)]
    public decimal? PreTaxPrice { get; set; }

    /// <summary>
    /// The price per item, excluding taxes and excluding discounts in shop and presentment currencies.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(32)]
    [JsonProperty("pre_tax_price_set", Order = 32)]
    public PriceSet? PreTaxPriceSet { get; set; }

    /// <summary>
    /// The price of the item before discounts have been applied.
    /// </summary>
    /// <remarks>Shopify returns this value as a string.</remarks>
    [System.Text.Json.Serialization.JsonPropertyOrder(7)]
    [JsonProperty("price", Order = 7)]
    public decimal? Price { get; set; }

    /// <summary>
    /// The price of the line item in shop and presentment currencies
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(30)]
    [JsonProperty("price_set", Order = 30)]
    public PriceSet? PriceSet { get; set; }

    /// <summary>
    /// This property is undocumented by Shopify.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(29)]
    [JsonProperty("product_exists", Order = 29)]
    public bool? ProductExists { get; set; }

    /// <summary>
    /// The unique numeric identifier for the product in the fulfillment. Can be null if the original product associated with the order is deleted at a later date
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(8)]
    [JsonProperty("product_id", Order = 8)]
    public long? ProductId { get; set; }

    /// <summary>
    /// An array of custom information for an item that has been added to the cart.
    /// Often used to provide product customization options.
    /// An array of <see cref="TaxLine"/> objects, each of which details the taxes applicable to this <see cref="LineItem"/>.
    /// </summary>
    /// <remarks>
    /// See https://github.com/nozzlegear/ShopifySharp/pull/461 for why the custom converter is required
    /// </remarks>
    [System.Text.Json.Serialization.JsonPropertyOrder(27)]
    [JsonProperty("properties", Order = 27)]
    [JsonConverter(typeof(NullOnErrorConverter))]
    public IEnumerable<LineItemProperty>? Properties { get; set; }

    /// <summary>
    /// The number of products that were purchased.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(9)]
    [JsonProperty("quantity", Order = 9)]
    public int? Quantity { get; set; }

    /// <summary>
    /// States whether or not the fulfillment requires shipping.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(10)]
    [JsonProperty("requires_shipping", Order = 10)]
    public bool? RequiresShipping { get; set; }

    /// <summary>
    /// A unique identifier of the item in the fulfillment.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(11)]
    [JsonProperty("sku", Order = 11)]
    public string? SKU { get; set; }

    /// <summary>
    /// States whether or not the product was taxable.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(18)]
    [JsonProperty("taxable", Order = 18)]
    public bool? Taxable { get; set; }

    /// <summary>
    /// An array of <see cref="TaxLine"/> objects, each of which details the taxes applicable to this <see cref="LineItem"/>.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(19)]
    [JsonProperty("tax_lines", Order = 19)]
    public IEnumerable<TaxLine>? TaxLines { get; set; }

    /// <summary>
    /// The payment gateway used to tender the tip, such as shopify_payments. Present only on tips.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(20)]
    [JsonProperty("tip_payment_gateway", NullValueHandling = NullValueHandling.Include, Order = 20)]
    public string? TipPaymentGateway { get; set; }

    /// <summary>
    /// Whether the tip_payment_gateway field is present or not.  If true, the line is a tip line.
    /// For a tip line, tip_payment_gateway is always specified (though it can be null).
    /// For a non tip line, tip_payment_gateway is never specified.
    /// </summary>
    /// <remarks>
    /// This is a Json.Net feature and not a Shopify API property. Refer to #706 for more details.
    /// </remarks>
    [System.Text.Json.Serialization.JsonPropertyOrder(22)]
    [JsonIgnore]
    public bool TipPaymentGatewaySpecified { get; set; }

    /// <summary>
    /// The payment method used to tender the tip, such as Visa. Present only on tips.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(21)]
    [JsonProperty("tip_payment_method", Order = 21)]
    public string? TipPaymentMethod { get; set; }

    /// <summary>
    /// The title of the product.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(12)]
    [JsonProperty("title", Order = 12)]
    public string? Title { get; set; }

    /// <summary>
    /// The total discount amount applied to this line item. This value is not subtracted in the line item price.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(23)]
    [JsonProperty("total_discount", Order = 23)]
    public decimal? TotalDiscount { get; set; }
    /// <summary>
    /// The total discount applied to the line item in shop and presentment currencies.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(24)]
    [JsonProperty("total_discount_set", Order = 24)]
    public PriceSet? TotalDiscountSet { get; set; }

    /// <summary>
    /// The id of the product variant. Can be null if the product purchased is not a variant.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(13)]
    [JsonProperty("variant_id", Order = 13)]
    public long? VariantId { get; set; }

    /// <summary>
    /// This property is undocumented by Shopify.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(28)]
    [JsonProperty("variant_inventory_management", Order = 28)]
    public string? VariantInventoryManagement { get; set; }

    /// <summary>
    /// The title of the product variant. Can be null if the product purchased is not a variant.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(14)]
    [JsonProperty("variant_title", Order = 14)]
    public string? VariantTitle { get; set; }

    /// <summary>
    /// The name of the supplier of the item.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(16)]
    [JsonProperty("vendor", Order = 16)]
    public string? Vendor { get; set; }
}
