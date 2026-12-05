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
    /// <summary>Gets or sets the harmonized system code.</summary>
    [JsonProperty("harmonized_system_code")]
    public string? HarmonizedSystemCode { get; set; }

    /// <summary>Gets or sets the country code of origin.</summary>
    [JsonProperty("country_code_of_origin")]
    public string? CountryCodeOfOrigin { get; set; }

    /// <summary>Gets or sets the price set.</summary>
    [JsonProperty("price_set")]
    public PriceSet? PriceSet { get; set; }

    /// <summary>Gets or sets the tax lines.</summary>
    [JsonProperty("tax_lines")]
    public IEnumerable<TaxLine>? TaxLines { get; set; }
}