// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify currency exchange adjustment.</summary>
public class CurrencyExchangeAdjustment : ShopifyObject
{
    /// <summary>
    /// The difference between the amounts on the associated transaction and the parent transaction.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("adjustment", Order = -1000)]
    public decimal? Adjustment { get; set; }

    /// <summary>
    /// The shop currency.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("currency", Order = -997)]
    public string? Currency { get; set; }

    /// <summary>
    /// The amount of the associated transaction in the shop currency.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("final_amount", Order = -998)]
    public decimal? FinalAmount { get; set; }

    /// <summary>
    /// The amount of the parent transaction in the shop currency.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("original_amount", Order = -999)]
    public decimal? OriginalAmount { get; set; }
}