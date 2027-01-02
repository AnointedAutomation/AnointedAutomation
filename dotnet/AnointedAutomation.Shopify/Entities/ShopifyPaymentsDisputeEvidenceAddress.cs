// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify shopify payments dispute evidence address.</summary>
public class ShopifyPaymentsDisputeEvidenceAddress
{
    /// <summary>
    /// The street address of the shipping / billing location.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("address1", Order = 0)]
    public string? Address1 { get; set; }

    /// <summary>
    /// The second line of the address. Typically the number of the apartment, suite, or unit.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("address2", Order = 1)]
    public string? Address2 { get; set; }

    /// <summary>
    /// The city of the shipping / billing location.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("city", Order = 2)]
    public string? City { get; set; }

    /// <summary>
    /// (Required) The two-letter country code (ISO 3166-1 alpha-2 format) of the shipping / billing location.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(4)]
    [JsonProperty("country_code", Order = 4)]
    public string? CountryCode { get; set; }

    /// <summary>
    /// The province of the shipping / billing location.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(5)]
    [JsonProperty("province", Order = 5)]
    public string? Province { get; set; }

    /// <summary>
    /// The province code of the shipping / billing location.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(6)]
    [JsonProperty("province_code", Order = 6)]
    public string? ProvinceCode { get; set; }

    /// <summary>
    /// The zip code of the shipping / billing location.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("zip", Order = 3)]
    public string? Zip { get; set; }
}
