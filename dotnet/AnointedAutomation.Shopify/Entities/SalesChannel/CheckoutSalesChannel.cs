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
    /// <summary>Gets or sets the completed at.</summary>
    [JsonProperty("completed_at")]
    public DateTimeOffset? CompletedAt { get; set; }

    /// <summary>Gets or sets the created at.</summary>
    [JsonProperty("created_at")]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>Gets or sets the currency.</summary>
    [JsonProperty("currency")]
    public string? Currency { get; set; }

    /// <summary>Gets or sets the presentment currency.</summary>
    [JsonProperty("presentment_currency")]
    public string? PresentmentCurrency { get; set; }

    /// <summary>Gets or sets the customer ID.</summary>
    [JsonProperty("customer_id")]
    public long? CustomerId { get; set; }

    /// <summary>Gets or sets the customer locale.</summary>
    [JsonProperty("customer_locale")]
    public string? CustomerLocale { get; set; }

    /// <summary>Gets or sets the device ID.</summary>
    [JsonProperty("device_id")]
    public string? DeviceId { get; set; }

    /// <summary>Gets or sets the discount code.</summary>
    [JsonProperty("discount_code")]
    public string? DiscountCode { get; set; }

    /// <summary>Gets or sets the email.</summary>
    [JsonProperty("email")]
    public string? Email { get; set; }

    /// <summary>Gets or sets the legal notice URL.</summary>
    [JsonProperty("legal_notice_url")]
    public Uri? LegalNoticeUrl { get; set; }

    /// <summary>Gets or sets the location ID.</summary>
    [JsonProperty("location_id")]
    public string? LocationId { get; set; }

    /// <summary>Gets or sets the name.</summary>
    [JsonProperty("name")]
    public string? Name { get; set; }

    /// <summary>Gets or sets the note.</summary>
    [JsonProperty("note")]
    public string? Note { get; set; }

    /// <summary>Gets or sets the note attributes.</summary>
    [JsonProperty("note_attributes")]
    public Dictionary<string, string>? NoteAttributes { get; set; }

    /// <summary>Gets or sets the order ID.</summary>
    [JsonProperty("order_id")]
    public string? OrderId { get; set; }

    /// <summary>Gets or sets the order status URL.</summary>
    [JsonProperty("order_status_url")]
    public Uri? OrderStatusUrl { get; set; }

    /// <summary>Gets or sets the order.</summary>
    [JsonProperty("order")]
    public Order? Order { get; set; }

    /// <summary>Gets or sets the payment due.</summary>
    [JsonProperty("payment_due")]
    public string? PaymentDue { get; set; }

    /// <summary>Gets or sets the payment URL.</summary>
    [JsonProperty("payment_url")]
    public Uri? PaymentUrl { get; set; }

    /// <summary>Gets or sets the payments.</summary>
    [JsonProperty("payments")]
    public PaymentSalesChannel[]? Payments { get; set; }

    /// <summary>Gets or sets the phone.</summary>
    [JsonProperty("phone")]
    public string? Phone { get; set; }

    /// <summary>Gets or sets the shopify payments account ID.</summary>
    [JsonProperty("shopify_payments_account_id")]
    public string? ShopifyPaymentsAccountId { get; set; }

    /// <summary>Gets or sets the privacy policy URL.</summary>
    [JsonProperty("privacy_policy_url")]
    public Uri? PrivacyPolicyUrl { get; set; }

    /// <summary>Gets or sets the refund policy URL.</summary>
    [JsonProperty("refund_policy_url")]
    public Uri? RefundPolicyUrl { get; set; }

    /// <summary>Gets or sets the requires shipping.</summary>
    [JsonProperty("requires_shipping")]
    public bool RequiresShipping { get; set; }

    /// <summary>Gets or sets the reservation time left.</summary>
    [JsonProperty("reservation_time_left")]
    public long ReservationTimeLeft { get; set; }

    /// <summary>Gets or sets the source identifier.</summary>
    [JsonProperty("source_identifier")]
    public string? SourceIdentifier { get; set; }

    /// <summary>Gets or sets the source name.</summary>
    [JsonProperty("source_name")]
    public string? SourceName { get; set; }

    /// <summary>Gets or sets the source URL.</summary>
    [JsonProperty("source_url")]
    public Uri? SourceUrl { get; set; }

    /// <summary>Gets or sets the subscription policy URL.</summary>
    [JsonProperty("subscription_policy_url")]
    public Uri? SubscriptionPolicyUrl { get; set; }

    /// <summary>Gets or sets the subtotal price.</summary>
    [JsonProperty("subtotal_price")]
    public string? SubtotalPrice { get; set; }

    /// <summary>Gets or sets the shipping policy URL.</summary>
    [JsonProperty("shipping_policy_url")]
    public Uri? ShippingPolicyUrl { get; set; }

    /// <summary>Gets or sets the tax exempt.</summary>
    [JsonProperty("tax_exempt")]
    public bool TaxExempt { get; set; }

    /// <summary>Gets or sets the taxes included.</summary>
    [JsonProperty("taxes_included")]
    public bool TaxesIncluded { get; set; }

    /// <summary>Gets or sets the terms of sale URL.</summary>
    [JsonProperty("terms_of_sale_url")]
    public Uri? TermsOfSaleUrl { get; set; }

    /// <summary>Gets or sets the terms of service URL.</summary>
    [JsonProperty("terms_of_service_url")]
    public Uri? TermsOfServiceUrl { get; set; }

    /// <summary>Gets or sets the token.</summary>
    [JsonProperty("token")]
    public string? Token { get; set; }

    /// <summary>Gets or sets the total price.</summary>
    [JsonProperty("total_price")]
    public string? TotalPrice { get; set; }

    /// <summary>Gets or sets the total tax.</summary>
    [JsonProperty("total_tax")]
    public string? TotalTax { get; set; }

    /// <summary>Gets or sets the total tip received.</summary>
    [JsonProperty("total_tip_received")]
    public string? TotalTipReceived { get; set; }

    /// <summary>Gets or sets the total line items price.</summary>
    [JsonProperty("total_line_items_price")]
    public string? TotalLineItemsPrice { get; set; }

    /// <summary>Gets or sets the updated at.</summary>
    [JsonProperty("updated_at")]
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>Gets or sets the user ID.</summary>
    [JsonProperty("user_id")]
    public string? UserId { get; set; }

    /// <summary>Gets or sets the web URL.</summary>
    [JsonProperty("web_url")]
    public Uri? WebUrl { get; set; }

    /// <summary>Gets or sets the line items.</summary>
    [JsonProperty("line_items")]
    public IEnumerable<CheckoutSalesChannelLineItem>? LineItems { get; set; }

    /// <summary>Gets or sets the gift cards.</summary>
    [JsonProperty("gift_cards")]
    public IEnumerable<GiftCard>? GiftCards { get; set; }

    /// <summary>Gets or sets the tax lines.</summary>
    [JsonProperty("tax_lines")]
    public IEnumerable<TaxLine>? TaxLines { get; set; }

    //[JsonProperty("tax_manipulations")]
    //public object[] TaxManipulations { get; set; }

    /// <summary>Gets or sets the shipping line.</summary>
    [JsonProperty("shipping_line")]
    public CheckoutShippingRate? ShippingLine { get; set; }

    /// <summary>Gets or sets the shipping rate.</summary>
    [JsonProperty("shipping_rate")]
    public CheckoutShippingRate? ShippingRate { get; set; }

    /// <summary>Gets or sets the shipping address.</summary>
    [JsonProperty("shipping_address")]
    public Address? ShippingAddress { get; set; }

    /// <summary>Gets or sets the credit card.</summary>
    [JsonProperty("credit_card")]
    public CreditCard? CreditCard { get; set; }

    /// <summary>Gets or sets the billing address.</summary>
    [JsonProperty("billing_address")]
    public Address? BillingAddress { get; set; }

    /// <summary>Gets or sets the applied discount.</summary>
    [JsonProperty("applied_discount")]
    public AppliedDiscount? AppliedDiscount { get; set; }
}