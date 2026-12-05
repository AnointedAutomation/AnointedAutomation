// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify credit card.</summary>
public class CreditCard
{
    /// <summary>Gets or sets the number.</summary>
    [JsonProperty("number")]
    public long? Number { get; set; }

    /// <summary>Gets or sets the first name.</summary>
    [JsonProperty("first_name")]
    public string? FirstName { get; set; }

    /// <summary>Gets or sets the last name.</summary>
    [JsonProperty("last_name")]
    public string? LastName { get; set; }

    /// <summary>Gets or sets the month.</summary>
    [JsonProperty("month")]
    public long? Month { get; set; }

    /// <summary>Gets or sets the year.</summary>
    [JsonProperty("year")]
    public long? Year { get; set; }

    /// <summary>Gets or sets the verification value.</summary>
    [JsonProperty("verification_value")]
    public long? VerificationValue { get; set; }
}