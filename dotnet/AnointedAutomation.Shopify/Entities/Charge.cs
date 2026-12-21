// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System;
using Newtonsoft.Json;
using AnointedAutomation.Shopify.Converters;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing an application charge.
/// </summary>
public class Charge : ShopifyObject
{
    /// <summary>
    /// The URL that the customer should be sent to, to accept or decline the application charge.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("confirmation_url", Order = -1000)]
    public string? ConfirmationUrl { get; set; }

    /// <summary>
    /// The date and time when the application charge was created.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("created_at", Order = -999)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// The currency of the price of the application charge.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("currency", Order = -992)]
    public string? Currency { get; set; }

    /// <summary>
    /// The name of the application charge.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("name", Order = -998)]
    public string? Name { get; set; }

    /// <summary>
    /// The price of the application charge.
    /// </summary>
    /// <remarks>Shopify returns this as a string, but JSON.net should be able to convert it to a decimal.</remarks>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("price", Order = -997)]
    public decimal? Price { get; set; }

    /// <summary>
    /// The URL the customer is sent to once they accept/decline a charge.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("return_url", Order = -996)]
    public string? ReturnUrl { get; set; }

    /// <summary>
    /// The status of the charged. Known values are 'pending', 'accepted', 'active', 'cancelled', 'declined' and 'expired'.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("status", Order = -995)]
    public string? Status { get; set; }

    /// <summary>
    /// States whether or not the application charge is a test transaction.
    /// </summary>
    /// <remarks>Valid values are 'true' or null. Needs a special converter to convert null to false and vice-versa.</remarks>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("test", NullValueHandling = NullValueHandling.Include, Order = -994), JsonConverter(typeof(FalseToNullConverter))]
    public bool? Test { get; set; }

    /// <summary>
    /// The date and time when the recurring application charge was last updated.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("updated_at", Order = -993)]
    public DateTimeOffset? UpdatedAt { get; set; }
}