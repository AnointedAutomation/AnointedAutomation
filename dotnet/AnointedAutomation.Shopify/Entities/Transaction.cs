// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing a Shopify transaction.
/// </summary>
public class Transaction : ShopifyObject
{
    /// <summary>
    /// The reason for the adjustment that is associated with the transaction. If the source_type is not an adjustment, the value will be null.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-974)]
    [JsonProperty("adjustment_reason", Order = -974)]
    public string? AdjustmentReason { get; set; }

    /// <summary>
    /// The amount of money that the transaction was for.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("amount", Order = -1000)]
    public decimal? Amount { get; set; }

    /// <summary>
    /// The authorization code associated with the transaction.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("authorization", Order = -999)]
    public string? Authorization { get; set; }

    /// <summary>
    /// The date and time when the Shopify Payments authorization expires.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("authorization_expires_at", Order = -998)]
    public DateTimeOffset? AuthorizationExpiresAt { get; set; }

    /// <summary>
    /// The date and time when the transaction was created.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("created_at", Order = -997)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// The three letter code (ISO 4217) for the currency used for the payment.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-984)]
    [JsonProperty("currency", Order = -984)]
    public string? Currency { get; set; }

    /// <summary>
    /// An adjustment on the transaction showing the amount lost or gained due to fluctuations in the currency exchange rate
    /// Requires the header X-Shopify-Api-Features = include-currency-exchange-adjustments
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-978)]
    [JsonProperty("currency_exchange_adjustment", Order = -978)]
    public CurrencyExchangeAdjustment? CurrencyExchangeAdjustment { get; set; }

    /// <summary>
    /// The unique identifier for the device.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("device_id", Order = -996)]
    public long? DeviceId { get; set; }

    /// <summary>
    /// A standardized error code, e.g. 'incorrect_number', independent of the payment provider. Value can be null. A full list of known values can be found at https://help.shopify.com/api/reference/transaction.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-988)]
    [JsonProperty("error_code", Order = -988)]
    public string? ErrorCode { get; set; }

    /// <summary>
    /// The name of the gateway the transaction was issued through.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("gateway", Order = -995)]
    public string? Gateway { get; set; }

    /// <summary>
    /// The kind of transaction. Known values are 'authorization', 'capture', 'sale', 'void' and 'refund'.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("kind", Order = -991)]
    public string? Kind { get; set; }

    /// <summary>
    /// This property is undocumented by Shopify.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-982)]
    [JsonProperty("location_id", Order = -982)]
    public long? LocationId { get; set; }

    /// <summary>
    /// The maximum amount that can be refunded
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-979)]
    [JsonProperty("maximum_refundable", Order = -979)]
    public decimal? MaximumRefundable { get; set; }

    /// <summary>
    /// This property is undocumented by Shopify.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-983)]
    [JsonProperty("message", Order = -983)]
    public string? Message { get; set; }

    /// <summary>
    /// A unique numeric identifier for the order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("order_id", Order = -990)]
    public long? OrderId { get; set; }

    /// <summary>
    /// This property is undocumented by Shopify.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-981)]
    [JsonProperty("parent_id", Order = -981)]
    public long? ParentId { get; set; }

    /// <summary>
    /// An object containing information about the credit card used for this transaction.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("payment_details", Order = -992)]
    public PaymentDetails? PaymentDetails { get; set; }

    /// <summary>
    /// Unique ID is now sent to payment providers when a customer pays at checkout.
    /// This ID can be used to match order information between Shopify and payment providers. An Order can have more than one Payment ID.
    /// It only includes successful or pending payments. It does not include captures and refunds.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-976)]
    [JsonProperty("payment_id", Order = -976)]
    public string? PaymentId { get; set; }

    /// <summary>
    /// payments_refund_attributes are available only if the following criteria apply:
    /// The store is on a Shopify Plus plan.
    /// The store uses Shopify Payments.
    /// The order transaction kind is either refund or void.
    /// If the criteria isn't met, then the payments_refund_attributes property is omitted.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-977)]
    [JsonProperty("payments_refund_attributes", Order = -977)]
    public PaymentsRefundAttributes? PaymentsRefundAttributes { get; set; }


    /// <summary>
    /// This property is undocumented by Shopify.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-980)]
    [JsonProperty("processed_at", Order = -980)]
    public DateTimeOffset? ProcessedAt { get; set; }
    /// <summary>
    /// Shopify does not currently offer documentation for this object.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("receipt", Order = -989)]
    public object? Receipt { get; set; }

    /// <summary>
    /// The origin of the transaction. Set to "external" to create a cash transaction for the associated order.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("source", Order = -993)]
    public string? Source { get; set; }

    /// <summary>
    /// The origin of the transaction. This is set by Shopify and cannot be overridden. Example values include: 'web', 'pos', 'iphone', 'android'.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("source_name", Order = -994)]
    public string? SourceName { get; private set; }

    /// <summary>
    /// The status of the transaction. Valid values are: pending, failure, success or error.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-987)]
    [JsonProperty("status", Order = -987)]
    public string? Status { get; set; }

    /// <summary>
    /// Whether the transaction is for testing purposes.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-986)]
    [JsonProperty("test", Order = -986)]
    public bool? Test { get; set; }

    /// <summary>
    /// Specifies the available amount with currency to capture on the gateway in shop and presentment currencies. Only available when an amount is capturable or manually mark as paid.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-975)]
    [JsonProperty("total_unsettled_set", Order = -975)]
    public PriceSet? TotalUnsettledSet { get; set; }

    /// <summary>
    /// The unique identifier for the user.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-985)]
    [JsonProperty("user_id", Order = -985)]
    public long? UserId { get; set; }
}
