// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify credit card.</summary>
public class CreditCard
{
    /// <summary>Gets or sets the first name.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("first_name", Order = 1)]
    public string? FirstName { get; set; }

    /// <summary>Gets or sets the last name.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("last_name", Order = 2)]
    public string? LastName { get; set; }

    /// <summary>Gets or sets the month.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("month", Order = 3)]
    public long? Month { get; set; }

    /// <summary>Gets or sets the number.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("number", Order = 0)]
    public long? Number { get; set; }

    /// <summary>Gets or sets the verification value.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(5)]
    [JsonProperty("verification_value", Order = 5)]
    public long? VerificationValue { get; set; }

    /// <summary>Gets or sets the year.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(4)]
    [JsonProperty("year", Order = 4)]
    public long? Year { get; set; }
}