// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify inventory item.</summary>
public class InventoryItem : ShopifyObject
{
    /// <summary>
    /// The unit cost of the inventory item.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("cost", Order = -998)]
    public decimal? Cost { get; set; }

    /// <summary>
    /// The two-digit code for the country where the inventory item was made.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("country_code_of_origin", Order = -997)]
    public string? CountryCodeOfOrigin { get; set; }

    /// <summary>
    /// An array of country-specific Harmonized System (HS) codes for the item. Used to determine duties when shipping the inventory item to certain countries.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("country_harmonized_system_codes", Order = -994)]
    public IEnumerable<HSCode>? CountryHarmonizedSystemCodes { get; set; }

    /// <summary>
    /// The date and time when the product variant was created. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("created_at", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -992)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// The general Harmonized System (HS) code for the inventory item. Used if a country-specific HS code is not available.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("harmonized_system_code", Order = -995)]
    public string? HarmonizedSystemCode { get; set; }

    /// <summary>
    /// The two-digit code for the province where the inventory item was made. Used only if the shipping provider for the inventory item is Canada Post.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("province_code_of_origin", Order = -996)]
    public string? ProvinceCodeOfOrigin { get; set; }

    /// <summary>
    /// Whether a customer needs to provide a shipping address when placing an order containing the inventory item.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("requires_shipping", Order = -993)]
    public bool? RequiresShipping { get; set; }

    /// <summary>
    /// The unique SKU (Stock Keeping Unit) of the inventory item.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("sku", Order = -1000)]
    public string? SKU { get; set; }

    /// <summary>
    /// Whether the inventory item is tracked. If true, then inventory quantity changes are tracked by Shopify.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("tracked", Order = -999)]
    public bool? Tracked { get; set; }

    /// <summary>
    /// The date and time when the product variant was last modified. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("updated_at", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -991)]
    public DateTimeOffset? UpdatedAt { get; set; }
}