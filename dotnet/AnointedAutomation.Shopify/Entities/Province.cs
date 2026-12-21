// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify province.</summary>
public class Province : ShopifyObject
{
    /// <summary>
    /// The two letter province or state code.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("code", Order = -998)]
    public string? Code { get; set; }

    /// <summary>
    /// The unique numeric identifier for the country.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("country_id", Order = -1000)]
    public long? CountryId { get; set; }

    /// <summary>
    /// The name of the province or state.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("name", Order = -999)]
    public string? Name { get; set; }

    /// <summary>
    /// The unique numeric identifier for the shipping zone.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("shipping_zone_id", Order = -994)]
    public long? ShippingZoneId { get; set; }

    /// <summary>
    ///  The tax value in decimal format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("tax", Order = -997)]
    public decimal? Tax { get; set; }

    /// <summary>
    /// The name of the tax as it is referred to in the applicable province/state. For example, in Ontario, Canada the tax is referred to as HST.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("tax_name", Order = -996)]
    public string? TaxName { get; set; }

    /// <summary>
    ///  The tax value in percent format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("tax_percentage", Order = -993)]
    public decimal? TaxPercentage { get; set; }

    /// <summary>
    /// A tax_type is applied for a compounded sales tax. For example, the Canadian HST is a compounded sales tax of both PST and GST.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("tax_type", Order = -995)]
    public string? TaxType { get; set; }
}