// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing a Shopify CarrierService.
/// </summary>
public class Carrier : ShopifyObject
{
    /// <summary>
    /// States whether or not this carrier service is active. Valid values are "true" and "false".
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("active", Order = -1000)]
    public bool? Active { get; set; }

    /// <summary>
    /// States the URL endpoint that shopify needs to retrieve shipping rates. This must be a public URL.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("callback_url", Order = -999)]
    public string? CallbackUrl { get; set; }

    /// <summary>
    /// Distinguishes between api or legacy carrier services.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("carrier_service_type", Order = -998)]
    public string? CarrierServiceType { get; set; }

    /// <summary>
    /// The format of the data returned by the URL endpoint. Valid values are "json" and "xml".
    /// If a format is not specified, it will default to json.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("format", Order = -995)]
    public string? Format { get; set; }

    /// <summary>
    /// The name of the shipping service as seen by merchants and their customers.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("name", Order = -997)]
    public string? Name { get; set; }

    /// <summary>
    /// States if merchants are able to send dummy data to your service through the Shopify admin
    /// to see shipping rate examples. Valid values are "true" and "false".
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("service_discovery", Order = -996)]
    public bool? ServiceDiscovery { get; set; }

}