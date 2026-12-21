// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify country.</summary>
public class Country : ShopifyObject
{
    /// <summary>
    /// The ISO 3166-1 alpha-2 two-letter country code for the country. The code for a given country will be the same as the code for the same country in another shop.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("code", Order = -998)]
    public string? Code { get; set; }

    /// <summary>
    /// The full name of the country, in English.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("name", Order = -1000)]
    public string? Name { get; set; }

    /// <summary>
    /// The sub-regions of a country. The term provinces also encompasses states.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("provinces", Order = -996)]
    public IEnumerable<Province>? Provinces { get; set; }

    /// <summary>
    /// The tax value in decimal format.
    /// </summary>
    /// <returns></returns>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("tax", Order = -999)]
    public decimal? Tax { get; set; }

    /// <summary>
    /// The name of the tax as it is referred to in the applicable province/state. For example, in Ontario, Canada the tax is referred to as HST.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("tax_name", Order = -997)]
    public string? TaxName { get; set; }
}