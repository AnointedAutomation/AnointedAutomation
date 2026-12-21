// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing a Shopify tender transaction.
/// Each tender transaction represents money passing between the merchant and a customer.
/// A tender transaction with a positive amount represents a transaction where the customer paid money to the merchant.
/// A negative amount represents a transaction where the merchant refunded money back to the customer.
/// Tender transactions represent transactions that modify the shop's balance.
/// </summary>
public class TenderTransaction : ShopifyObject
{
    /// <summary>
    /// The amount of the tender transaction in the shop's currency.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("amount", Order = -999)]
    public decimal? Amount { get; set; }

    /// <summary>
    /// The three letter code (ISO 4217) for the currency used for the tender transaction.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("currency", Order = -998)]
    public string? Currency { get; set; }

    /// <summary>
    /// The ID of the order that the tender transaction belongs to.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("order_id", Order = -1000)]
    public long? OrderId { get; set; }

    /// <summary>
    /// An object containing information about the payment instrument used for this transaction.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("payment_details", Order = -993)]
    public PaymentDetails? PaymentDetails { get; set; }

    /// <summary>
    /// The payment method used for this transaction.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("payment_method", Order = -992)]
    public string? PaymentMethod { get; set; }

    /// <summary>
    /// The date and time when the tender transaction was processed.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("processed_at", Order = -995)]
    public DateTimeOffset? ProcessedAt { get; set; }

    /// <summary>
    /// The remote (gateway) reference associated with the tender.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("remote_reference", Order = -994)]
    public string? RemoteReference { get; set; }

    /// <summary>
    /// Whether the tender transaction is a test transaction.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("test", Order = -996)]
    public bool? Test { get; set; }

    /// <summary>
    /// The ID of the user logged into the Shopify POS device that processed the tender transaction, if applicable.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("user_id", Order = -997)]
    public long? UserId { get; set; }
}