// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An entity representing a Shopify product.
/// </summary>
public class Checkout : ShopifyObject
{
    /// <summary>
    /// The full recovery URL to be sent to a customer to recover their abandoned checkout.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("abandoned_checkout_url", Order = -1000)]
    public string? AbandonedCheckoutUrl { get; set; }

    /// <summary>
    /// The mailing address associated with the payment method.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("billing_address", Order = -999)]
    public Address? BillingAddress { get; set; }

    /// <summary>
    /// Indicates whether or not the person who placed the order would like to receive email
    /// updates from the shop. This is set when checking the "I want to receive occasional
    /// emails about new products, promotions and other news" checkbox during checkout.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("buyer_accepts_marketing", Order = -998)]
    public bool? BuyerAcceptsMarketing { get; set; }

    /// <summary>
    /// Unique identifier for a particular cart that is attached to a particular order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("cart_token", Order = -997)]
    public string? CartToken { get; set; }

    /// <summary>
    /// The date and time when the abandoned cart was completed. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("closed_at", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -996)]
    public DateTimeOffset? ClosedAt { get; set; }

    /// <summary>
    /// The date and time when the abandoned cart was last modified. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("completed_at", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -995)]
    public DateTimeOffset? CompletedAt { get; set; }

    /// <summary>
    /// The date and time when the abandoned cart was created. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("created_at", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -994)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// The three letter code (ISO 4217) for the currency used for the payment.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("currency", Order = -993)]
    public string? Currency { get; set; }

    /// <summary>
    /// Information about the customer.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("customer", Order = -992)]
    public Customer? Customer { get; set; }

    /// <summary>
    /// The two or three-letter language code, optionally followed by a region modifier. Example values: en, en-CA.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("customer_locale", Order = -991)]
    public string? CustomerLocale { get; set; }

    /// <summary>
    /// The ID of the Shopify POS device that created the checkout.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("device_id", Order = -990)]
    public long? DeviceId { get; set; }

    /// <summary>
    /// Applicable discount codes that can be applied to the order. If no codes exist the value will default to blank.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("discount_codes", Order = -989)]
    public IEnumerable<DiscountCode>? DiscountCodes { get; set; }

    /// <summary>
    /// The customer's email address.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-988)]
    [JsonProperty("email", Order = -988)]
    public string? Email { get; set; }

    /// <summary>
    /// The payment gateway used.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-987)]
    [JsonProperty("gateway", Order = -987)]
    public string? Gateway { get; set; }

    /// <summary>
    /// The URL for the page where the buyer landed when entering the shop.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-986)]
    [JsonProperty("landing_site", Order = -986)]
    public string? LandingSite { get; set; }

    /// <summary>
    /// A list of line item objects, each one containing information about an item in the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-985)]
    [JsonProperty("line_items", Order = -985)]
    public IEnumerable<CheckoutLineItem>? LineItems { get; set; }

    /// <summary>
    /// The ID of the physical location where the checkout was processed.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-984)]
    [JsonProperty("location_id", Order = -984)]
    public long? LocationId { get; set; }

    /// <summary>
    /// The text of an optional note that a shop owner can attach to the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-983)]
    [JsonProperty("note", Order = -983)]
    public string? Note { get; set; }

    /// <summary>
    /// The customer's phone number for receiving SMS notifications.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-982)]
    [JsonProperty("phone", Order = -982)]
    public string? Phone { get; set; }

    /// <summary>
    /// The three-letter code (ISO 4217 format) of the currency that the customer used at checkout.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-981)]
    [JsonProperty("presentment_currency", Order = -981)]
    public string? PresentmentCurrency { get; set; }

    /// <summary>
    /// The website that the customer clicked on to come to the shop.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-980)]
    [JsonProperty("referring_site", Order = -980)]
    public string? ReferringSite { get; set; }

    /// <summary>
    /// The mailing address to where the order will be shipped. This address is optional and will not be available on orders that do not require one.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-979)]
    [JsonProperty("shipping_address", Order = -979)]
    public Address? ShippingAddress { get; set; }

    /// <summary>
    /// An array of shipping line objects, each of which details the shipping methods used.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-978)]
    [JsonProperty("shipping_lines", Order = -978)]
    public IEnumerable<ShippingLine>? ShippingLines { get; set; }

    /// <summary>
    /// Where the checkout originated. Known values are: "web", "pos", "iphone", and "android"
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-977)]
    [JsonProperty("source_name", Order = -977)]
    public string? SourceName { get; set; }

    /// <summary>
    /// Price of the order before shipping and taxes
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-976)]
    [JsonProperty("subtotal_price", Order = -976)]
    public decimal? SubtotalPrice { get; set; }

    /// <summary>
    /// Whether taxes are included in the price.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-974)]
    [JsonProperty("taxes_included", Order = -974)]
    public bool? TaxesIncluded { get; set; }

    /// <summary>
    /// An array of tax line objects, each of which details the taxes applicable to the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-975)]
    [JsonProperty("tax_lines", Order = -975)]
    public IEnumerable<TaxLine>? TaxLines { get; set; }

    /// <summary>
    /// Unique identifier for a particular order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-973)]
    [JsonProperty("token", Order = -973)]
    public string? Token { get; set; }

    /// <summary>
    /// The total amount of the discounts to be applied to the price of the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-972)]
    [JsonProperty("total_discounts", Order = -972)]
    public decimal? TotalDiscounts { get; set; }

    /// <summary>
    /// The total duties of the checkout in presentment currency.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-971)]
    [JsonProperty("total_duties", Order = -971)]
    public decimal? TotalDuties { get; set; }

    /// <summary>
    /// The sum of all the prices of all the items in the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-970)]
    [JsonProperty("total_line_items_price", Order = -970)]
    public decimal? TotalLineItemsPrice { get; set; }

    /// <summary>
    /// The sum of all the prices of all the items in the order, taxes and discounts included.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-969)]
    [JsonProperty("total_price", Order = -969)]
    public decimal? TotalPrice { get; set; }

    /// <summary>
    /// The sum of all the taxes applied to the line items in the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-968)]
    [JsonProperty("total_tax", Order = -968)]
    public decimal? TotalTax { get; set; }

    /// <summary>
    /// The sum of all the weights of the line items in the order, in grams.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-967)]
    [JsonProperty("total_weight", Order = -967)]
    public decimal? TotalWeight { get; set; }

    /// <summary>
    /// The date and time when the abandoned cart was last modified. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-966)]
    [JsonProperty("updated_at", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -966)]
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>
    /// The ID of the user who created the checkout.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-965)]
    [JsonProperty("user_id", Order = -965)]
    public long? UserId { get; set; }
}