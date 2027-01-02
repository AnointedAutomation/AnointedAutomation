// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System;
using Newtonsoft.Json;
using AnointedAutomation.Shopify.Converters;
using AnointedAutomation.Serialization.Newtonsoft;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify gift card.</summary>
public class GiftCard : ShopifyObject
{
    /// <summary>
    /// A unique numeric identifier of the application that issued the gift card (if it was issued by an application).
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("api_client_id", Order = -992)]
    public long? ApiClientId { get; set; }

    /// <summary>
    /// Returns the amount of money remaining on the gift card.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("balance", Order = -1000)]
    public decimal? Balance { get; set; }

    /// <summary>
    /// Thethe gift card code. Only for Creation
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-985)]
    [JsonProperty("code", Order = -985)]
    public string? Code { get; set; }

    /// <summary>
    /// The date and time when the gift card was created.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("created_at", Order = -999)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// The three letter code (ISO 4217) for the currency used for the gift card.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("currency", Order = -997)]
    public string? Currency { get; set; }

    /// <summary>
    /// The id of a customer who is associated with this gift card.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("customer_id", Order = -990)]
    public long? CustomerId { get; set; }

    /// <summary>
    /// The date and time when the gift card was disabled.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("disabled_at", Order = -995)]
    public DateTimeOffset? DisabledAt { get; set; }

    /// <summary>
    /// The date and time when the gift card will expire.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("expires_on", Order = -994)]
    [JsonConverter(typeof(DateFormatConverter), "yyyy-MM-dd")]
    public DateTimeOffset? ExpiresOn { get; set; }


    /// <summary>
    /// Returns the initial amount of money on the gift card.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("initial_value", Order = -996)]
    public decimal? InitialValue { get; set; }


    /// <summary>
    /// The last four characters of the gift card code. Because gift cards are alternate payment methods, the full code cannot be retrieved.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-987)]
    [JsonProperty("last_characters", Order = -987)]
    public string? LastCharacters { get; set; }


    /// <summary>
    /// A unique numeric identifier of the line_item that caused the creation of this gift card (if it was created by an order).
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("line_item_id", Order = -993)]
    public long? LineItemId { get; set; }


    /// <summary>
    /// The text of an optional note that a shop owner can attach to the gift card. Not visible to merchants.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("note", Order = -989)]
    public string? Note { get; set; }

    /// <summary>
    /// A unique numeric identifier of the order that caused the creation of this gift card (if it was created by an order).
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-986)]
    [JsonProperty("order_id", Order = -986)]
    public long? OrderId { get; set; }

    /// <summary>
    /// When specified, the gift card will be rendered using gift_card.SUFFIX.liquid instead of gift_card.liquid.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-988)]
    [JsonProperty("template_suffix", Order = -988)]
    public string? TemplateSuffix { get; set; }

    /// <summary>
    /// The date and time when the gift card was updated.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("updated_at", Order = -998)]
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>
    /// A unique numeric identifier of the user that issued the gift card (if it was issued by a user).
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("user_id", Order = -991)]
    public long? UserId { get; set; }
}