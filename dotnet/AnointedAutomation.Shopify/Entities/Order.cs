// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing a Shopify order.
/// </summary>
public class Order : ShopifyObject
{
    /// <summary>
    /// Unique identifier of the app who created the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("app_id", Order = -1000)]
    public long? AppId { get; set; }

    /// <summary>
    /// The mailing address associated with the payment method. This address is an optional field that will not be available on orders that do not require one.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("billing_address", Order = -999)]
    public Address? BillingAddress { get; set; }

    /// <summary>
    /// The IP address of the browser used by the customer when placing the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("browser_ip", Order = -998)]
    public string? BrowserIp { get; set; }

    /// <summary>
    /// Indicates whether or not the person who placed the order would like to receive email updates from the shop.
    /// This is set when checking the "I want to receive occasional emails about new products, promotions and other news" checkbox during checkout.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("buyer_accepts_marketing", Order = -997)]
    public bool? BuyerAcceptsMarketing { get; set; }

    /// <summary>
    /// The date and time when the order was cancelled. If the order was not cancelled, this value is null.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("cancelled_at", Order = -995)]
    public DateTimeOffset? CancelledAt { get; set; }

    /// <summary>
    /// The reason why the order was cancelled. If the order was not cancelled, this value is null. Known values are "customer", "fraud", "inventory" and "other".
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("cancel_reason", Order = -996)]
    public string? CancelReason { get; set; }

    /// <summary>
    /// Unique identifier for a particular cart that is attached to a particular order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("cart_token", Order = -994)]
    public string? CartToken { get; set; }
    /// <summary>
    /// ID of the checkout that's associated with the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("checkout_id", Order = -992)]
    public long? CheckoutId { get; set; }


    /// <summary>
    /// A unique value when referencing the <see cref="AnointedAutomation.Shopify.Checkout"/> that's associated with the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("checkout_token", Order = -993)]
    public string? CheckoutToken { get; set; }

    /// <summary>
    /// A <see cref="AnointedAutomation.Shopify.ClientDetails"/> object containing information about the client.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("client_details", Order = -991)]
    public ClientDetails? ClientDetails { get; set; }

    /// <summary>
    /// The date and time when the order was closed. If the order was not clsoed, this value is null.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("closed_at", Order = -990)]
    public DateTimeOffset? ClosedAt { get; set; }
    /// <summary>Gets or sets the company.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-919)]
    [JsonProperty("company", Order = -919)]
    public OrderCompany? Company { get; set; }

    /// <summary>
    /// Whether inventory has been reserved for the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("confirmed", Order = -989)]
    public bool? Confirmed { get; set; }


    /// <summary>
    /// The date and time when the order was created in Shopify.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-988)]
    [JsonProperty("created_at", Order = -988)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// The three letter code (ISO 4217) for the currency used for the payment.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-987)]
    [JsonProperty("currency", Order = -987)]
    public string? Currency { get; set; }


    /// <summary>
    /// The current subtotal price of the order in the shop currency. The value of this field reflects order edits, returns, and refunds.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-932)]
    [JsonProperty("current_subtotal_price", Order = -932)]
    public decimal? CurrentSubtotalPrice { get; set; }

    /// <summary>
    /// The current subtotal price of the order in shop and presentment currencies. The amount values associated with this field reflect order edits, returns, and refunds.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-931)]
    [JsonProperty("current_subtotal_price_set", Order = -931)]
    public PriceSet? CurrentSubtotalPriceSet { get; set; }

    /// <summary>
    /// The current total additional fees on the order in shop and presentment currencies. The amount values associated with this field reflect order edits, returns, and refunds.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-923)]
    [JsonProperty("current_total_additional_fees_set", Order = -923)]
    public PriceSet? CurrentTotalAdditionalFeesSet { get; set; }


    /// <summary>
    /// The current total discounts on the order in the shop currency. The value of this field reflects order edits, returns, and refunds.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-930)]
    [JsonProperty("current_total_discounts", Order = -930)]
    public decimal? CurrentTotalDiscounts { get; set; }

    /// <summary>
    /// The current total discounts on the order in shop and presentment currencies. The amount values associated with this field reflect order edits, returns, and refunds.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-929)]
    [JsonProperty("current_total_discounts_set", Order = -929)]
    public PriceSet? CurrentTotalDiscountsSet { get; set; }

    /// <summary>
    /// The current total duties charged on the order in shop and presentment currencies.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-943)]
    [JsonProperty("current_total_duties_set", Order = -943)]
    public PriceSet? CurrentTotalDutiesSet { get; set; }


    /// <summary>
    /// The current total price of the order in the shop currency. The value of this field reflects order edits, returns, and refunds.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-928)]
    [JsonProperty("current_total_price", Order = -928)]
    public decimal? CurrentTotalPrice { get; set; }

    /// <summary>
    /// The current total price of the order in shop and presentment currencies. The amount values associated with this field reflect order edits, returns, and refunds.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-927)]
    [JsonProperty("current_total_price_set", Order = -927)]
    public PriceSet? CurrentTotalPriceSet { get; set; }


    /// <summary>
    /// The current total taxes charged on the order in the shop currency. The value of this field reflects order edits, returns, or refunds.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-926)]
    [JsonProperty("current_total_tax", Order = -926)]
    public decimal? CurrentTotalTax { get; set; }

    /// <summary>
    /// The current total taxes charged on the order in shop and presentment currencies. The amount values associated with this field reflect order edits, returns, and refunds.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-925)]
    [JsonProperty("current_total_tax_set", Order = -925)]
    public PriceSet? CurrentTotalTaxSet { get; set; }

    /// <summary>
    /// A <see cref="AnointedAutomation.Shopify.Customer"/> object containing information about the customer. This value may be null if the order was created through Shopify POS.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-986)]
    [JsonProperty("customer", Order = -986)]
    public Customer? Customer { get; set; }

    /// <summary>
    /// The two or three letter language code, optionally followed by a region modifier. Example values could be 'en', 'en-CA', 'en-PIRATE'.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-985)]
    [JsonProperty("customer_locale", Order = -985)]
    public string? CustomerLocale { get; set; }

    /// <summary>
    /// The unique numeric identifier of the POS device used.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-984)]
    [JsonProperty("device_id", Order = -984)]
    public long? DeviceId { get; set; }

    /// <summary>
    /// An ordered list of amounts allocated by discount applications. Each discount allocation is associated to a particular discount application.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-982)]
    [JsonProperty("discount_applications", Order = -982)]
    public IEnumerable<DiscountApplication>? DiscountApplications { get; set; }

    /// <summary>
    /// Applicable discount codes that can be applied to the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-983)]
    [JsonProperty("discount_codes", Order = -983)]
    public IEnumerable<DiscountCode>? DiscountCodes { get; set; }

    /// <summary>
    /// The order's email address. Note: On and after 2015-11-03, you should be using the order's <c>contact_email</c> to refer to the customer's email address.
    /// Between 2015-11-03 and 2015-12-03, updates to an order's email will also update the customer's email. This is temporary so apps can be migrated over to
    /// doing customer updates rather than order updates to change the contact email. After 2015-12-03, updating updating an order's email will no longer update
    /// the customer's email and apps will have to use the customer update endpoint to do so.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-981)]
    [JsonProperty("email", Order = -981)]
    public string? Email { get; set; }

    /// <summary>
    /// Indicates whether taxes on an order are estimated. Will be set to false when taxes on an order are finalized and aren't subject to any change.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-933)]
    [JsonProperty("estimated_taxes", Order = -933)]
    public bool? EstimatedTaxes { get; set; }

    /// <summary>
    /// The financial status of an order. Known values are "authorized", "paid", "pending", "partially_paid", "partially_refunded", "refunded" and "voided".
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-980)]
    [JsonProperty("financial_status", Order = -980)]
    public string? FinancialStatus { get; set; }

    /// <summary>
    /// An array of <see cref="Fulfillment"/> objects for this order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-979)]
    [JsonProperty("fulfillments", Order = -979)]
    public IEnumerable<Fulfillment>? Fulfillments { get; set; }

    /// <summary>
    /// The fulfillment status for this order. Known values are 'fulfilled', 'null' and 'partial'.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-978)]
    [JsonProperty("fulfillment_status", Order = -978)]
    public string? FulfillmentStatus { get; set; }

    /// <summary>
    /// The URL for the page where the buyer landed when entering the shop.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-975)]
    [JsonProperty("landing_site", Order = -975)]
    public string? LandingSite { get; set; }

    /// <summary>
    /// An array of <see cref="LineItem"/> objects, each one containing information about an item in the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-974)]
    [JsonProperty("line_items", Order = -974)]
    public IEnumerable<LineItem>? LineItems { get; set; }

    /// <summary>
    /// The unique numeric identifier for the physical location at which the order was processed. Only present on orders processed at point of sale.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-973)]
    [JsonProperty("location_id", Order = -973)]
    public long? LocationId { get; set; }

    /// <summary>
    /// Additional metadata about the <see cref="Order"/>. Note: This is not naturally returned with a <see cref="Order"/> response, as
    /// Shopify will not return <see cref="Order"/> metafields unless specified. Instead, you need to query metafields through the Shopify metafields API.
    /// Uses include: Creating, updating, and deserializing webhook bodies that include them.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-944)]
    [JsonProperty("metafields", Order = -944)]
    public IEnumerable<MetaField>? Metafields { get; set; }

    /// <summary>
    /// The customer's order name as represented by a number, e.g. '#1001'.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-972)]
    [JsonProperty("name", Order = -972)]
    public string? Name { get; set; }

    /// <summary>
    /// The text of an optional note that a shop owner can attach to the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-971)]
    [JsonProperty("note", Order = -971)]
    public string? Note { get; set; }

    /// <summary>
    /// Extra information that is added to the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-970)]
    [JsonProperty("note_attributes", Order = -970)]
    public IEnumerable<NoteAttribute>? NoteAttributes { get; set; }

    /// <summary>
    /// Numerical identifier unique to the shop. A number is sequential and starts at 1000.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-969)]
    [JsonProperty("number", Order = -969)]
    public int? Number { get; set; }

    /// <summary>
    /// A unique numeric identifier for the order. This one is used by the shop owner and customer.
    /// This is different from the id property, which is also a unique numeric identifier for the order, but used for API purposes.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-968)]
    [JsonProperty("order_number", Order = -968)]
    public int? OrderNumber { get; set; }

    /// <summary>
    /// The URL pointing to the order status web page. The URL will be null unless the order was created from a checkout.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-967)]
    [JsonProperty("order_status_url", Order = -967)]
    public string? OrderStatusUrl { get; set; }

    /// <summary>
    /// The original total additional fees on the order in shop and presentment currencies.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-922)]
    [JsonProperty("original_total_additional_fees_set", Order = -922)]
    public PriceSet? OriginalTotalAdditionalFeesSet { get; set; }

    /// <summary>
    /// The original total duties charged on the order in shop and presentment currencies.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-942)]
    [JsonProperty("original_total_duties_set", Order = -942)]
    public PriceSet? OriginalTotalDutiesSet { get; set; }

    /// <summary>
    /// The list of all payment gateways used for the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-966)]
    [JsonProperty("payment_gateway_names", Order = -966)]
    public IEnumerable<string>? PaymentGatewayNames { get; set; }


    /// <summary>
    /// The terms and conditions under which a payment should be processed.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-924)]
    [JsonProperty("payment_terms", Order = -924)]
    public PaymentTerms? PaymentTerms { get; set; }

    /// <summary>
    /// The customer's phone number.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-977)]
    [JsonProperty("phone", Order = -977)]
    public string? Phone { get; set; }

    /// <summary>
    /// The purchase order number associated to this order
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-921)]
    [JsonProperty("po_number", Order = -921)]
    public string? PoNumber { get; set; }

    /// <summary>
    /// The three letter code (ISO 4217) for the currency used used to display prices to the customer.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-941)]
    [JsonProperty("presentment_currency", Order = -941)]
    public string? PresentmentCurrency { get; set; }

    /// <summary>
    /// The date that the order was processed at.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-965)]
    [JsonProperty("processed_at", Order = -965)]
    public DateTimeOffset? ProcessedAt { get; set; }

    /// <summary>
    /// The website that the customer clicked on to come to the shop.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-964)]
    [JsonProperty("referring_site", Order = -964)]
    public string? ReferringSite { get; set; }

    /// <summary>
    /// The list of <see cref="Refund"/> objects applied to the order
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-963)]
    [JsonProperty("refunds", Order = -963)]
    public IEnumerable<Refund>? Refunds { get; set; }

    /// <summary>
    /// The mailing address to where the order will be shipped. This address is optional and will not be available on orders that do not require one.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-962)]
    [JsonProperty("shipping_address", Order = -962)]
    public Address? ShippingAddress { get; set; }

    /// <summary>
    /// An array of <see cref="ShippingLine"/> objects, each of which details the shipping methods used.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-961)]
    [JsonProperty("shipping_lines", Order = -961)]
    public IEnumerable<ShippingLine>? ShippingLines { get; set; }

    /// <summary>
    /// The ID of the order placed on the originating platform. This value doesn't correspond to the Shopify ID that's generated from a completed draft
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-960)]
    [JsonProperty("source_identifier", Order = -960)]
    public string? SourceIdentifier { get; set; }

    /// <summary>
    /// Where the order originated. May only be set during creation, and is not writeable thereafter.
    /// Orders created via the API may be assigned any string of your choice except for "web", "pos", "iphone", and "android".
    /// Default is "api".
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-959)]
    [JsonProperty("source_name", Order = -959)]
    public string? SourceName { get; set; }

    /// <summary>
    /// Price of the order before shipping and taxes
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-958)]
    [JsonProperty("subtotal_price", Order = -958)]
    public decimal? SubtotalPrice { get; set; }

    /// <summary>
    /// The subtotal of the order in shop and presentment currencies.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-937)]
    [JsonProperty("subtotal_price_set", Order = -937)]
    public PriceSet? SubtotalPriceSet { get; set; }
    /// <summary>
    /// Tags are additional short descriptors, commonly used for filtering and searching, formatted as a string of comma-separated values.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-976)]
    [JsonProperty("tags", Order = -976)]
    public string? Tags { get; set; }
    /// <summary>
    /// States whether or not taxes are included in the order subtotal.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-956)]
    [JsonProperty("taxes_included", Order = -956)]
    public bool? TaxesIncluded { get; set; }
    /// <summary>
    /// Whether this order was exempt from taxes.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-920)]
    [JsonProperty("tax_exempt", Order = -920)]
    public bool? TaxExempt { get; set; }

    /// <summary>
    /// An array of <see cref="TaxLine"/> objects, each of which details the total taxes applicable to the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-957)]
    [JsonProperty("tax_lines", Order = -957)]
    public IEnumerable<TaxLine>? TaxLines { get; set; }
    /// <summary>
    /// States whether this is a test order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-955)]
    [JsonProperty("test", Order = -955)]
    public bool? Test { get; set; }

    /// <summary>
    /// Unique identifier for a particular order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-954)]
    [JsonProperty("token", Order = -954)]
    public string? Token { get; set; }

    /// <summary>
    /// The total amount of the discounts applied to the price of the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-953)]
    [JsonProperty("total_discounts", Order = -953)]
    public decimal? TotalDiscounts { get; set; }

    /// <summary>
    /// The total discounts applied to the price of the order in shop and presentment currencies.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-939)]
    [JsonProperty("total_discounts_set", Order = -939)]
    public PriceSet? TotalDiscountsSet { get; set; }

    /// <summary>
    /// The sum of all the prices of all the items in the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-952)]
    [JsonProperty("total_line_items_price", Order = -952)]
    public decimal? TotalLineItemsPrice { get; set; }

    /// <summary>
    /// The total of all line item prices in shop and presentment currencies.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-940)]
    [JsonProperty("total_line_items_price_set", Order = -940)]
    public PriceSet? TotalLineItemsPriceSet { get; set; }


    /// <summary>
    /// The total outstanding amount of the order in the shop currency.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-935)]
    [JsonProperty("total_outstanding", Order = -935)]
    public string? TotalOutstanding { get; set; }
    /// <summary>
    /// The sum of all the prices of all the items in the order, with taxes and discounts included (must be positive).
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-950)]
    [JsonProperty("total_price", Order = -950)]
    public decimal? TotalPrice { get; set; }

    /// <summary>
    /// The total price of the order in shop and presentment currencies.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-936)]
    [JsonProperty("total_price_set", Order = -936)]
    public PriceSet? TotalPriceSet { get; set; }

    /// <summary>
    /// The total shipping price of the order, excluding discounts and returns, in shop and presentment currencies.
    /// If taxes_included is set to true, then total_shipping_price_set includes taxes.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-938)]
    [JsonProperty("total_shipping_price_set", Order = -938)]
    public PriceSet? TotalShippingPriceSet { get; set; }

    /// <summary>
    /// The sum of all the taxes applied to the order (must be positive).
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-949)]
    [JsonProperty("total_tax", Order = -949)]
    public decimal? TotalTax { get; set; }
    /// <summary>
    /// The total tax applied to the order in shop and presentment currencies.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-934)]
    [JsonProperty("total_tax_set", Order = -934)]
    public PriceSet? TotalTaxSet { get; set; }

    /// <summary>
    /// The sum of all the tips in the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-951)]
    [JsonProperty("total_tip_received", Order = -951)]
    public decimal? TotalTipReceived { get; set; }

    /// <summary>
    /// The sum of all the weights of the line items in the order, in grams.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-948)]
    [JsonProperty("total_weight", Order = -948)]
    public long? TotalWeight { get; set; }

    /// <summary>
    /// An array of <see cref="Transaction"/> objects that detail all of the transactions in
    /// this order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-945)]
    [JsonProperty("transactions", Order = -945)]
    public IEnumerable<Transaction>? Transactions { get; set; }

    /// <summary>
    /// The date and time when the order was last modified.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-947)]
    [JsonProperty("updated_at", Order = -947)]
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>
    /// The unique numerical identifier for the user logged into the terminal at the time the order was processed at. Only present on orders processed at point of sale.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-946)]
    [JsonProperty("user_id", Order = -946)]
    public long? UserId { get; set; }
}
