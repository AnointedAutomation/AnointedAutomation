// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>
/// This is used to view shipping zones, their countries, provinces, and shipping rates.
/// </summary>
public class ShippingZone : ShopifyObject
{
    /// <summary>
    /// Information about carrier shipping providers and the rates used.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("carrier_shipping_rate_providers", Order = -996)]
    public IEnumerable<CarrierShippingRateProvider>? CarrierShippingRateProviders { get; set; }

    /// <summary>
    /// A list of countries that belong to the shipping zone.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("countries", Order = -999)]
    public IEnumerable<Country>? Countries { get; set; }

    /// <summary>
    /// The name of the shipping zone, specified by the user.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("name", Order = -1000)]
    public string? Name { get; set; }

    /// <summary>
    /// Information about price based shipping rates used.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("price_based_shipping_rates", Order = -997)]
    public IEnumerable<PriceBasedShippingRate>? PriceBasedShippingRates { get; set; }

    /// <summary>
    /// Information about weight based shipping rates used.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("weight_based_shipping_rates", Order = -998)]
    public IEnumerable<WeightBasedShippingRate>? WeightBasedShippingRates { get; set; }
}