// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify price.</summary>
public class Price
{
    /// <summary>
    /// The three-letter code (ISO 4217 format) for currency.
    /// </summary>
    [JsonProperty("currency_code")]
    public string? CurrencyCode { get; set; }

    /// <summary>
    /// The amount in the currency.
    /// </summary>
    [JsonProperty("amount")]
    public decimal? Amount { get; set; }
}