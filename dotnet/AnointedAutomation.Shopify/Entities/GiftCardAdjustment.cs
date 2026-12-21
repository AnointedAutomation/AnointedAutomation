// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify gift card adjustment.</summary>
public class GiftCardAdjustment : ShopifyObject
{
    /// <summary>
    /// A number (signed) representing the value of the adjustment.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("amount", Order = -998)]
    public decimal Amount { get; set; }

    /// <summary>
    /// A unique numeric identifier of the application that issued the adjustment (if it was issued by an application).
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("api_client_id", Order = -994)]
    public long? ApiClientId { get; set; }

    /// <summary>
    /// The date and time when the adjustment was created. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("created_at", Order = -991)]
    public DateTime? CreatedAt { get; set; }

    /// <summary>
    /// A unique numeric identifier for gift card the adjustment is applied onto.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("gift_card_id", Order = -1000)]
    public long? GiftCardId { get; set; }

    /// <summary>
    /// The text of an optional note that can be attached to the adjustment.
    /// This value is not visible to customers.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("note", Order = -997)]
    public string? Note { get; set; }

    /// <summary>
    /// A numeric sequence number for this adjustment with respect to the gift card.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("number", Order = -999)]
    public int? Number { get; set; }

    /// <summary>
    /// A unique numeric identifier of the order transaction that issued the adjustment
    /// (if it was caused by an application of a gift card to an order).
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("order_transaction_id", Order = -992)]
    public long? OrderTransactionId { get; set; }

    /// <summary>
    /// The date and time when the adjustment was imported, in ISO 8601 format.
    /// This value can be set to dates in the past when importing from other systems.
    /// If no value is provided, it will be auto-generated.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("processed_at", Order = -989)]
    public DateTime? ProcessedAt { get; set; }

    /// <summary>
    /// The text of an optional reference note that can be attached to the adjustment.
    /// This value is not visible to customers.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("remote_transaction_ref", Order = -996)]
    public string? RemoteTransactionRef { get; set; }

    /// <summary>
    /// An optional reference URL that can be attached to the adjustment.
    /// This value is not visible to customers.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("remote_transaction_url", Order = -995)]
    public string? RemoteTransactionUrl { get; set; }

    /// <summary>
    /// The date and time when the gift card adjustment was updated in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("updated_at", Order = -990)]
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// A unique numeric identifier of the user that issued the adjustment (if it was issued by a user).
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("user_id", Order = -993)]
    public long? UserId { get; set; }

}