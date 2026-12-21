// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using AnointedAutomation.Shopify.Converters;
using AnointedAutomation.Serialization.Newtonsoft;
using System.Collections.Generic;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify line item.</summary>
public class LineItem : ShopifyObject
{
    /// <summary>
    /// A list of attributed staffs for this line item
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-968)]
    [JsonProperty("attributed_staffs", Order = -968)]
    public IEnumerable<LineItemAttributedStaff>? AttributedStaffs { get; set; }

    /// <summary>
    /// Gets or sets the current quantity of the item (If the Quantity is ajusted after the order is created this will show the current quantity).
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("current_quantity", Order = -993)]
    public int? CurrentQuantity { get; set; }

    /// <summary>
    /// An ordered list of amounts allocated by discount applications. Each discount allocation is associated to a particular discount application.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-977)]
    [JsonProperty("discount_allocations", Order = -977)]
    public IEnumerable<DiscountAllocation>? DiscountAllocations { get; set; }


    /// <summary>
    /// A list of duty objects, each containing information about a duty on the line item
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-970)]
    [JsonProperty("duties", Order = -970)]
    public IEnumerable<LineItemDuty>? Duties { get; set; }

    /// <summary>
    /// The amount available to fulfill. This is the quantity - max(refunded_quantity, fulfilled_quantity) - pending_fulfilled_quantity.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("fulfillable_quantity", Order = -1000)]
    public int? FulfillableQuantity { get; set; }

    /// <summary>
    /// A unique identifier for a quantity of items within a single fulfillment. An order can have multiple fulfillment line items.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-969)]
    [JsonProperty("fulfillment_line_item_id", Order = -969)]
    public long? FulfillmentLineItemId { get; set; }

    /// <summary>
    /// Service provider who is doing the fulfillment. Valid values are either "manual" or the name of the provider. eg: "amazon", "shipwire", etc.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("fulfillment_service", Order = -999)]
    public string? FulfillmentService { get; set; }

    /// <summary>
    /// The fulfillment status of this line item. Known values are 'fulfilled', 'null' and 'partial'.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("fulfillment_status", Order = -998)]
    public string? FulfillmentStatus { get; set; }

    /// <summary>
    /// States whether the order used a gift card.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-985)]
    [JsonProperty("gift_card", Order = -985)]
    public bool? GiftCard { get; set; }

    /// <summary>
    /// The weight of the item in grams.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("grams", Order = -997)]
    public long? Grams { get; set; }

    /// <summary>
    /// The name of the product variant.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-987)]
    [JsonProperty("name", Order = -987)]
    public string? Name { get; set; }

    /// <summary>
    /// The price per item, excluding taxes and excluding discounts.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-972)]
    [JsonProperty("pre_tax_price", Order = -972)]
    public decimal? PreTaxPrice { get; set; }

    /// <summary>
    /// The price per item, excluding taxes and excluding discounts in shop and presentment currencies.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-971)]
    [JsonProperty("pre_tax_price_set", Order = -971)]
    public PriceSet? PreTaxPriceSet { get; set; }

    /// <summary>
    /// The price of the item before discounts have been applied.
    /// </summary>
    /// <remarks>Shopify returns this value as a string.</remarks>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("price", Order = -996)]
    public decimal? Price { get; set; }

    /// <summary>
    /// The price of the line item in shop and presentment currencies
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-973)]
    [JsonProperty("price_set", Order = -973)]
    public PriceSet? PriceSet { get; set; }

    /// <summary>
    /// This property is undocumented by Shopify.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-974)]
    [JsonProperty("product_exists", Order = -974)]
    public bool? ProductExists { get; set; }

    /// <summary>
    /// The unique numeric identifier for the product in the fulfillment. Can be null if the original product associated with the order is deleted at a later date
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("product_id", Order = -995)]
    public long? ProductId { get; set; }

    /// <summary>
    /// An array of custom information for an item that has been added to the cart.
    /// Often used to provide product customization options.
    /// An array of <see cref="TaxLine"/> objects, each of which details the taxes applicable to this <see cref="LineItem"/>.
    /// </summary>
    /// <remarks>
    /// See https://github.com/nozzlegear/ShopifySharp/pull/461 for why the custom converter is required
    /// </remarks>
    [System.Text.Json.Serialization.JsonPropertyOrder(-976)]
    [JsonProperty("properties", Order = -976)]
    [JsonConverter(typeof(NullOnErrorConverter))]
    public IEnumerable<LineItemProperty>? Properties { get; set; }

    /// <summary>
    /// The number of products that were purchased.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("quantity", Order = -994)]
    public int? Quantity { get; set; }

    /// <summary>
    /// States whether or not the fulfillment requires shipping.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("requires_shipping", Order = -992)]
    public bool? RequiresShipping { get; set; }

    /// <summary>
    /// A unique identifier of the item in the fulfillment.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("sku", Order = -991)]
    public string? SKU { get; set; }

    /// <summary>
    /// States whether or not the product was taxable.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-984)]
    [JsonProperty("taxable", Order = -984)]
    public bool? Taxable { get; set; }

    /// <summary>
    /// An array of <see cref="TaxLine"/> objects, each of which details the taxes applicable to this <see cref="LineItem"/>.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-983)]
    [JsonProperty("tax_lines", Order = -983)]
    public IEnumerable<TaxLine>? TaxLines { get; set; }

    /// <summary>
    /// The payment gateway used to tender the tip, such as shopify_payments. Present only on tips.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-982)]
    [JsonProperty("tip_payment_gateway", NullValueHandling = NullValueHandling.Include, Order = -982)]
    public string? TipPaymentGateway { get; set; }

    /// <summary>
    /// Whether the tip_payment_gateway field is present or not.  If true, the line is a tip line.
    /// For a tip line, tip_payment_gateway is always specified (though it can be null).
    /// For a non tip line, tip_payment_gateway is never specified.
    /// </summary>
    /// <remarks>
    /// This is a Json.Net feature and not a Shopify API property. Refer to #706 for more details.
    /// </remarks>
    [System.Text.Json.Serialization.JsonPropertyOrder(-980)]
    [JsonIgnore]
    public bool TipPaymentGatewaySpecified { get; set; }

    /// <summary>
    /// The payment method used to tender the tip, such as Visa. Present only on tips.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-981)]
    [JsonProperty("tip_payment_method", Order = -981)]
    public string? TipPaymentMethod { get; set; }

    /// <summary>
    /// The title of the product.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("title", Order = -990)]
    public string? Title { get; set; }

    /// <summary>
    /// The total discount amount applied to this line item. This value is not subtracted in the line item price.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-979)]
    [JsonProperty("total_discount", Order = -979)]
    public decimal? TotalDiscount { get; set; }

    /// <summary>
    /// The total discount applied to the line item in shop and presentment currencies.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-978)]
    [JsonProperty("total_discount_set", Order = -978)]
    public PriceSet? TotalDiscountSet { get; set; }

    /// <summary>
    /// The id of the product variant. Can be null if the product purchased is not a variant.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("variant_id", Order = -989)]
    public long? VariantId { get; set; }
    /// <summary>
    /// This property is undocumented by Shopify.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-975)]
    [JsonProperty("variant_inventory_management", Order = -975)]
    public string? VariantInventoryManagement { get; set; }

    /// <summary>
    /// The title of the product variant. Can be null if the product purchased is not a variant.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-988)]
    [JsonProperty("variant_title", Order = -988)]
    public string? VariantTitle { get; set; }

    /// <summary>
    /// The name of the supplier of the item.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-986)]
    [JsonProperty("vendor", Order = -986)]
    public string? Vendor { get; set; }
}