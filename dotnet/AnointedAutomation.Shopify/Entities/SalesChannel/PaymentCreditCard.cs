// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify payment credit card.</summary>
public class PaymentCreditCard
{
    /// <summary>Gets or sets the brand.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(4)]
    [JsonProperty("brand", Order = 4)]
    public string? Brand { get; set; }

    /// <summary>Gets or sets the customer ID.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(7)]
    [JsonProperty("customer_id", Order = 7)]
    public long CustomerId { get; set; }

    /// <summary>Gets or sets the expiry month.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(5)]
    [JsonProperty("expiry_month", Order = 5)]
    public long ExpiryMonth { get; set; }

    /// <summary>Gets or sets the expiry year.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(6)]
    [JsonProperty("expiry_year", Order = 6)]
    public long ExpiryYear { get; set; }

    /// <summary>Gets or sets the first digits.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("first_digits", Order = 2)]
    public long FirstDigits { get; set; }

    /// <summary>Gets or sets the first name.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("first_name", Order = 0)]
    public string? FirstName { get; set; }

    /// <summary>Gets or sets the last digits.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("last_digits", Order = 3)]
    public long LastDigits { get; set; }

    /// <summary>Gets or sets the last name.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("last_name", Order = 1)]
    public string? LastName { get; set; }
}