// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing a physical store location.
/// </summary>
public class Location : ShopifyObject
{
    /// <summary>
    /// Whether the location is active.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("active", Order = -1000)]
    public bool? Active { get; set; }

    /// <summary>
    /// The first line of the address.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("address1", Order = -998)]
    public string? Address1 { get; set; }

    /// <summary>
    /// The second line of the address.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("address2", Order = -997)]
    public string? Address2 { get; set; }

    /// <summary>
    /// The city the location is in.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("city", Order = -995)]
    public string? City { get; set; }

    /// <summary>
    /// The country the location is in.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("country", Order = -992)]
    public string? Country { get; set; }

    /// <summary>
    /// The code of the country the location is in.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("country_code", Order = -990)]
    public string? CountryCode { get; set; }

    /// <summary>
    /// The name of the country the location is in.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("country_name", Order = -991)]
    public string? CountryName { get; set; }

    /// <summary>
    /// The date and time when the location was created.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-988)]
    [JsonProperty("created_at", Order = -988)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// Whether this is a fulfillment service location. If true, then the location is a fulfillment service location. If false, then the location was created by the merchant and isn't tied to a fulfillment service.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-986)]
    [JsonProperty("legacy", Order = -986)]
    public bool? Legacy { get; set; }

    /// <summary>
    /// The localized name of the location's country.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-985)]
    [JsonProperty("localized_country_name", Order = -985)]
    public string? LocalizedCountryName { get; set; }

    /// <summary>
    /// The localized name of the location's region. Typically a province, state, or prefecture.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-984)]
    [JsonProperty("localized_province_name", Order = -984)]
    public string? LocalizedProvinceName { get; set; }

    /// <summary>
    /// The name of the location.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("name", Order = -999)]
    public string? Name { get; set; }

    /// <summary>
    /// The phone number of the location. Can contain special chars like - and +.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("phone", Order = -989)]
    public string? Phone { get; set; }

    /// <summary>
    /// The province the location is in.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("province", Order = -994)]
    public string? Province { get; set; }

    /// <summary>
    /// The code of the province the location is in.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("province_code", Order = -993)]
    public string? ProvinceCode { get; set; }

    /// <summary>
    /// The date and time when the location was last updated.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-987)]
    [JsonProperty("updated_at", Order = -987)]
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>
    /// The zip or postal code.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("zip", Order = -996)]
    public string? Zip { get; set; }
}