// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify merchant request options.</summary>
public class MerchantRequestOptions
{
    /// <summary>Gets or sets the date.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("date", Order = 2)]
    public DateTimeOffset? Date { get; set; }

    /// <summary>Gets or sets the note.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("note", Order = 1)]
    public string? Note { get; set; }

    /// <summary>Gets or sets the shipping method.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("shipping_method", Order = 0)]
    public string? ShippingMethod { get; set; }
}