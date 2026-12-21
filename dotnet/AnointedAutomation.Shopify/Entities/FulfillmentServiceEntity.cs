// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing a Shopify fulfillment service.
/// </summary>
public class FulfillmentServiceEntity : ShopifyObject
{
    /// <summary>
    /// States the URL endpoint that Shopify needs to retrieve inventory and tracking updates.
    /// This field is necessary if either inventory_management or tracking_support is set to "true".
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("callback_url", Order = -999)]
    public string? CallbackUrl { get; set; }

    /// <summary>
    /// This property is undocumented by Shopify.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("email", Order = -990)]
    public string? Email { get; set; }

    /// <summary>
    /// Specifies the format of the API output. Valid values are "json" and "xml".
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("format", Order = -998)]
    public string? Format { get; set; }

    /// <summary>
    /// A human-friendly unique string for the fulfillment service generated from its title.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("handle", Order = -997)]
    public string? Handle { get; set; }

    /// <summary>
    /// This property is undocumented by Shopify.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("include_pending_stock", Order = -989)]
    public bool? IncludePendingStock { get; set; }

    /// <summary>
    /// States if the fulfillment service tracks product inventory and provides updates to Shopify.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("inventory_management", Order = -996)]
    public bool? InventoryManagement { get; set; }

    /// <summary>
    /// The unique identifier of the location tied to the fulfillment service
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("location_id", Order = -995)]
    public long? LocationId { get; set; }

    /// <summary>
    /// The name of the fulfillment service as seen by merchants and their customers.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("name", Order = -1000)]
    public string? Name { get; set; }

    /// <summary>
    /// States if the fulfillment service allows products to have more than 1 shipping location
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("permits_sku_sharing", Order = -992)]
    public bool? PermitsSkuSharing { get; set; }

    /// <summary>
    /// A unique identifier for the fulfillment service provider.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("provider_id", Order = -994)]
    public string? ProviderId { get; set; }


    /// <summary>
    /// States if the fulfillment service requires products to be physically shipped.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("requires_shipping_method", Order = -993)]
    public bool? RequiresShippingMethod { get; set; }

    /// <summary>
    /// This property is undocumented by Shopify.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-988)]
    [JsonProperty("service_name", Order = -988)]
    public string? ServiceName { get; set; }

    /// <summary>
    /// States if the fulfillment service provides tracking numbers for packages.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("tracking_support", Order = -991)]
    public bool? TrackingSupport { get; set; }
}
