// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify checkout sales channel.</summary>
[JsonObject(ItemNullValueHandling = NullValueHandling.Ignore)]
public class CheckoutSalesChannel
{
    /// <summary>Gets or sets the applied discount.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(52)]
    [JsonProperty("applied_discount", Order = 52)]
    public AppliedDiscount? AppliedDiscount { get; set; }

    /// <summary>Gets or sets the billing address.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(51)]
    [JsonProperty("billing_address", Order = 51)]
    public Address? BillingAddress { get; set; }

    /// <summary>Gets or sets the completed at.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("completed_at", Order = 0)]
    public DateTimeOffset? CompletedAt { get; set; }

    /// <summary>Gets or sets the created at.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("created_at", Order = 1)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>Gets or sets the credit card.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(50)]
    [JsonProperty("credit_card", Order = 50)]
    public CreditCard? CreditCard { get; set; }

    /// <summary>Gets or sets the currency.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("currency", Order = 2)]
    public string? Currency { get; set; }

    /// <summary>Gets or sets the customer ID.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(4)]
    [JsonProperty("customer_id", Order = 4)]
    public long? CustomerId { get; set; }

    /// <summary>Gets or sets the customer locale.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(5)]
    [JsonProperty("customer_locale", Order = 5)]
    public string? CustomerLocale { get; set; }

    /// <summary>Gets or sets the device ID.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(6)]
    [JsonProperty("device_id", Order = 6)]
    public string? DeviceId { get; set; }

    /// <summary>Gets or sets the discount code.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(7)]
    [JsonProperty("discount_code", Order = 7)]
    public string? DiscountCode { get; set; }

    /// <summary>Gets or sets the email.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(8)]
    [JsonProperty("email", Order = 8)]
    public string? Email { get; set; }

    /// <summary>Gets or sets the gift cards.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(45)]
    [JsonProperty("gift_cards", Order = 45)]
    public IEnumerable<GiftCard>? GiftCards { get; set; }

    /// <summary>Gets or sets the legal notice URL.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(9)]
    [JsonProperty("legal_notice_url", Order = 9)]
    public Uri? LegalNoticeUrl { get; set; }

    /// <summary>Gets or sets the line items.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(44)]
    [JsonProperty("line_items", Order = 44)]
    public IEnumerable<CheckoutSalesChannelLineItem>? LineItems { get; set; }

    /// <summary>Gets or sets the location ID.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(10)]
    [JsonProperty("location_id", Order = 10)]
    public string? LocationId { get; set; }

    /// <summary>Gets or sets the name.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(11)]
    [JsonProperty("name", Order = 11)]
    public string? Name { get; set; }

    /// <summary>Gets or sets the note.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(12)]
    [JsonProperty("note", Order = 12)]
    public string? Note { get; set; }

    /// <summary>Gets or sets the note attributes.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(13)]
    [JsonProperty("note_attributes", Order = 13)]
    public Dictionary<string, string>? NoteAttributes { get; set; }

    /// <summary>Gets or sets the order.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(16)]
    [JsonProperty("order", Order = 16)]
    public Order? Order { get; set; }

    /// <summary>Gets or sets the order ID.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(14)]
    [JsonProperty("order_id", Order = 14)]
    public string? OrderId { get; set; }

    /// <summary>Gets or sets the order status URL.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(15)]
    [JsonProperty("order_status_url", Order = 15)]
    public Uri? OrderStatusUrl { get; set; }

    /// <summary>Gets or sets the payment due.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(17)]
    [JsonProperty("payment_due", Order = 17)]
    public string? PaymentDue { get; set; }

    /// <summary>Gets or sets the payments.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(19)]
    [JsonProperty("payments", Order = 19)]
    public PaymentSalesChannel[]? Payments { get; set; }

    /// <summary>Gets or sets the payment URL.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(18)]
    [JsonProperty("payment_url", Order = 18)]
    public Uri? PaymentUrl { get; set; }

    /// <summary>Gets or sets the phone.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(20)]
    [JsonProperty("phone", Order = 20)]
    public string? Phone { get; set; }

    /// <summary>Gets or sets the presentment currency.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("presentment_currency", Order = 3)]
    public string? PresentmentCurrency { get; set; }

    /// <summary>Gets or sets the privacy policy URL.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(22)]
    [JsonProperty("privacy_policy_url", Order = 22)]
    public Uri? PrivacyPolicyUrl { get; set; }

    /// <summary>Gets or sets the refund policy URL.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(23)]
    [JsonProperty("refund_policy_url", Order = 23)]
    public Uri? RefundPolicyUrl { get; set; }

    /// <summary>Gets or sets the requires shipping.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(24)]
    [JsonProperty("requires_shipping", Order = 24)]
    public bool RequiresShipping { get; set; }

    /// <summary>Gets or sets the reservation time left.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(25)]
    [JsonProperty("reservation_time_left", Order = 25)]
    public long ReservationTimeLeft { get; set; }

    /// <summary>Gets or sets the shipping address.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(49)]
    [JsonProperty("shipping_address", Order = 49)]
    public Address? ShippingAddress { get; set; }

    //[JsonProperty("tax_manipulations")]
    //public object[] TaxManipulations { get; set; }

    /// <summary>Gets or sets the shipping line.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(47)]
    [JsonProperty("shipping_line", Order = 47)]
    public CheckoutShippingRate? ShippingLine { get; set; }

    /// <summary>Gets or sets the shipping policy URL.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(31)]
    [JsonProperty("shipping_policy_url", Order = 31)]
    public Uri? ShippingPolicyUrl { get; set; }

    /// <summary>Gets or sets the shipping rate.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(48)]
    [JsonProperty("shipping_rate", Order = 48)]
    public CheckoutShippingRate? ShippingRate { get; set; }

    /// <summary>Gets or sets the shopify payments account ID.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(21)]
    [JsonProperty("shopify_payments_account_id", Order = 21)]
    public string? ShopifyPaymentsAccountId { get; set; }

    /// <summary>Gets or sets the source identifier.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(26)]
    [JsonProperty("source_identifier", Order = 26)]
    public string? SourceIdentifier { get; set; }

    /// <summary>Gets or sets the source name.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(27)]
    [JsonProperty("source_name", Order = 27)]
    public string? SourceName { get; set; }

    /// <summary>Gets or sets the source URL.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(28)]
    [JsonProperty("source_url", Order = 28)]
    public Uri? SourceUrl { get; set; }

    /// <summary>Gets or sets the subscription policy URL.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(29)]
    [JsonProperty("subscription_policy_url", Order = 29)]
    public Uri? SubscriptionPolicyUrl { get; set; }

    /// <summary>Gets or sets the subtotal price.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(30)]
    [JsonProperty("subtotal_price", Order = 30)]
    public string? SubtotalPrice { get; set; }

    /// <summary>Gets or sets the taxes included.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(33)]
    [JsonProperty("taxes_included", Order = 33)]
    public bool TaxesIncluded { get; set; }

    /// <summary>Gets or sets the tax exempt.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(32)]
    [JsonProperty("tax_exempt", Order = 32)]
    public bool TaxExempt { get; set; }

    /// <summary>Gets or sets the tax lines.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(46)]
    [JsonProperty("tax_lines", Order = 46)]
    public IEnumerable<TaxLine>? TaxLines { get; set; }

    /// <summary>Gets or sets the terms of sale URL.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(34)]
    [JsonProperty("terms_of_sale_url", Order = 34)]
    public Uri? TermsOfSaleUrl { get; set; }

    /// <summary>Gets or sets the terms of service URL.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(35)]
    [JsonProperty("terms_of_service_url", Order = 35)]
    public Uri? TermsOfServiceUrl { get; set; }

    /// <summary>Gets or sets the token.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(36)]
    [JsonProperty("token", Order = 36)]
    public string? Token { get; set; }

    /// <summary>Gets or sets the total line items price.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(40)]
    [JsonProperty("total_line_items_price", Order = 40)]
    public string? TotalLineItemsPrice { get; set; }

    /// <summary>Gets or sets the total price.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(37)]
    [JsonProperty("total_price", Order = 37)]
    public string? TotalPrice { get; set; }

    /// <summary>Gets or sets the total tax.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(38)]
    [JsonProperty("total_tax", Order = 38)]
    public string? TotalTax { get; set; }

    /// <summary>Gets or sets the total tip received.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(39)]
    [JsonProperty("total_tip_received", Order = 39)]
    public string? TotalTipReceived { get; set; }

    /// <summary>Gets or sets the updated at.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(41)]
    [JsonProperty("updated_at", Order = 41)]
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>Gets or sets the user ID.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(42)]
    [JsonProperty("user_id", Order = 42)]
    public string? UserId { get; set; }

    /// <summary>Gets or sets the web URL.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(43)]
    [JsonProperty("web_url", Order = 43)]
    public Uri? WebUrl { get; set; }
}