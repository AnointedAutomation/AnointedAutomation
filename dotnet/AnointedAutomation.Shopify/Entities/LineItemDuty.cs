// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System.Collections.Generic;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify line item duty.</summary>
public class LineItemDuty : ShopifyObject
{
    /// <summary>Gets or sets the country code of origin.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("country_code_of_origin", Order = -999)]
    public string? CountryCodeOfOrigin { get; set; }

    /// <summary>Gets or sets the harmonized system code.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("harmonized_system_code", Order = -1000)]
    public string? HarmonizedSystemCode { get; set; }

    /// <summary>Gets or sets the price set.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("price_set", Order = -998)]
    public PriceSet? PriceSet { get; set; }

    /// <summary>Gets or sets the tax lines.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("tax_lines", Order = -997)]
    public IEnumerable<TaxLine>? TaxLines { get; set; }
}