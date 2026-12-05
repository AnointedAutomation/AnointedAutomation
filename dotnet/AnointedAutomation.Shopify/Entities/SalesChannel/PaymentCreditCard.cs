// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify payment credit card.</summary>
public class PaymentCreditCard
{
    /// <summary>Gets or sets the first name.</summary>
    [JsonProperty("first_name")]
    public string? FirstName { get; set; }

    /// <summary>Gets or sets the last name.</summary>
    [JsonProperty("last_name")]
    public string? LastName { get; set; }

    /// <summary>Gets or sets the first digits.</summary>
    [JsonProperty("first_digits")]
    public long FirstDigits { get; set; }

    /// <summary>Gets or sets the last digits.</summary>
    [JsonProperty("last_digits")]
    public long LastDigits { get; set; }

    /// <summary>Gets or sets the brand.</summary>
    [JsonProperty("brand")]
    public string? Brand { get; set; }

    /// <summary>Gets or sets the expiry month.</summary>
    [JsonProperty("expiry_month")]
    public long ExpiryMonth { get; set; }

    /// <summary>Gets or sets the expiry year.</summary>
    [JsonProperty("expiry_year")]
    public long ExpiryYear { get; set; }

    /// <summary>Gets or sets the customer ID.</summary>
    [JsonProperty("customer_id")]
    public long CustomerId { get; set; }
}