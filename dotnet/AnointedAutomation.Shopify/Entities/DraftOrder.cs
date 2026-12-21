// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify draft order.</summary>
public class DraftOrder : ShopifyObject
{
    /// <summary>
    /// Discount which will be applied to the line item or the overall order. A draft order line_item can have one discount. A draft order can have one order-level discount.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-983)]
    [JsonProperty("applied_discount", Order = -983)]
    public AppliedDiscount? AppliedDiscount { get; set; }

    /// <summary>
    /// The mailing address associated with the payment method. This address is an optional field that will not be available on orders that do not require one.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("billing_address", Order = -996)]
    public Address? BillingAddress { get; set; }

    /// <summary>
    /// Date at which order is created and the draft order changes to completed status. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-978)]
    [JsonProperty("completed_at", Order = -978)]
    public DateTimeOffset? CompletedAt { get; set; }

    /// <summary>
    /// This auto-generated property is the date and time when the draft order was created in Shopify, in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-977)]
    [JsonProperty("created_at", Order = -977)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// The three letter code (ISO 4217) for the currency used for the payment.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("currency", Order = -992)]
    public string? Currency { get; set; }

    /// <summary>
    /// Customer associated with the draft order. Customer associated with the draft order. Used to load/remove the associated customer with customer id. When a customer is loaded, the customer’s email address is also assocaited.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("customer", Order = -998)]
    public Customer? Customer { get; set; }

    /// <summary>
    /// The customer's email address.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("email", Order = -993)]
    public string? Email { get; set; }

    /// <summary>
    /// This auto-generated property is the date and time when the invoice was emailed to the customer, in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("invoice_sent_at", Order = -991)]
    public DateTimeOffset? InvoiceSentAt { get; set; }

    /// <summary>
    /// The URL for the invoice.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("invoice_url", Order = -990)]
    public string? InvoiceUrl { get; set; }

    /// <summary>
    /// Product variant line item or custom line item associated to the draft order. Each draft order must include at least one line_item.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("line_items", Order = -989)]
    public IEnumerable<DraftLineItem>? LineItems { get; set; }

    /// <summary>
    /// Additional metadata about the <see cref="DraftOrder"/>. Note: This is not naturally returned with a <see cref="DraftOrder"/> response, as
    /// Shopify will not return <see cref="DraftOrder"/> metafields unless specified. Instead, you need to query metafields through the Shopify metafields API.
    /// Uses include: Creating, updating, and deserializing webhook bodies that include them.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-974)]
    [JsonProperty("metafields", Order = -974)]
    public IEnumerable<MetaField>? Metafields { get; set; }

    /// <summary>
    /// Name of the draft order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("name", Order = -999)]
    public string? Name { get; set; }

    /// <summary>
    /// The text of an optional note that a shop owner can attach to the draft order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("note", Order = -995)]
    public string? Note { get; set; }

    /// <summary>
    /// Extra information that is added to the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("note_attributes", Order = -994)]
    public IEnumerable<NoteAttribute>? NoteAttributes { get; set; }

    /// <summary>
    /// The unique numeric identifier for the order associated to the draft order, once created.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("order_id", Order = -1000)]
    public long? OrderId { get; set; }

    /// <summary>
    /// The terms and conditions under which a payment should be processed.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-972)]
    [JsonProperty("payment_terms", Order = -972)]
    public PaymentTerms? PaymentTerms { get; set; }

    /// <summary>
    /// The mailing address to where the order will be shipped. This address is optional and will not be available on orders that do not require one.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("shipping_address", Order = -997)]
    public Address? ShippingAddress { get; set; }

    /// <summary>
    /// Details the shipping method used.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-988)]
    [JsonProperty("shipping_line", Order = -988)]
    public DraftShippingLine? ShippingLine { get; set; }

    /// <summary>
    /// Once a draft order is set to status completed the only further draft order modifications that can be made are adding tags or metafields. No other draft order actions are permitted.
    /// Known values are "open", "invoice_sent", and "completed".
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-975)]
    [JsonProperty("status", Order = -975)]
    public string? Status { get; set; }

    /// <summary>
    /// Price of the order before shipping and taxes
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-980)]
    [JsonProperty("subtotal_price", Order = -980)]
    public decimal? SubtotalPrice { get; set; }

    /// <summary>
    /// Tags are additional short descriptors, commonly used for filtering and searching, formatted as a string of comma-separated values.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-987)]
    [JsonProperty("tags", Order = -987)]
    public string? Tags { get; set; }

    /// <summary>
    /// States whether or not taxes are included in the order subtotal.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-982)]
    [JsonProperty("taxes_included", Order = -982)]
    public bool? TaxesIncluded { get; set; }

    /// <summary>
    /// Sets whether or not taxes are exempt for the draft order. If this field is set to false, then Shopify will refer to the taxable field for each line_item. If a customer is applied to the draft order, then Shopify will use the customer's tax_exempt field instead.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-986)]
    [JsonProperty("tax_exempt", Order = -986)]
    public bool? TaxExempt { get; set; }

    /// <summary>
    /// Whether the customer is exempt from paying specific taxes on their order
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-985)]
    [JsonProperty("tax_exemptions", Order = -985)]
    public IEnumerable<string>? TaxExemptions { get; set; }

    /// <summary>
    /// An array of tax_line objects, each of which details the total taxes applicable to the order. When creating an order through the API, tax lines may be specified on the order or the line items but not both. Tax lines specified on the order are split on the taxable line items in the created order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-984)]
    [JsonProperty("tax_lines", Order = -984)]
    public IEnumerable<TaxLine>? TaxLines { get; set; }

    /// <summary>
    /// The sum of all the prices of all the items in the order, taxes and discounts included (must be positive).
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-979)]
    [JsonProperty("total_price", Order = -979)]
    public decimal? TotalPrice { get; set; }

    /// <summary>
    /// The sum of all the taxes applied to the order (must be positive).
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-981)]
    [JsonProperty("total_tax", Order = -981)]
    public decimal? TotalTax { get; set; }

    /// <summary>
    /// The date and time when the order was last modified. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-976)]
    [JsonProperty("updated_at", Order = -976)]
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>
    /// An optional boolean that you can send as part of a draft order object to load customer shipping information.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-973)]
    [JsonProperty("use_customer_default_address", Order = -973)]
    public bool? UseCustomerDefaultAddress { get; set; }
}