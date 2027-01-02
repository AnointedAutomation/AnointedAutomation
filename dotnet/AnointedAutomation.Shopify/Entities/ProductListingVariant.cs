// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify product listing variant.</summary>
public class ProductListingVariant : ShopifyObject
{

    /// <summary>
    /// Available current product variant
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("available", Order = -1000)]
    public bool? Available { get; set; }

    /// <summary>
    /// The barcode, UPC or ISBN number for the product.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-985)]
    [JsonProperty("barcode", Order = -985)]
    public string? Barcode { get; set; }

    /// <summary>
    /// The competitors prices for the same item.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("compare_at_price", DefaultValueHandling = DefaultValueHandling.IgnoreAndPopulate, Order = -990)]
    public decimal? CompareAtPrice { get; set; }

    /// <summary>
    /// The date and time when the product variant was created. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("created_at", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -989)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// Service that is doing the fulfillment. Can be 'manual' or any custom string.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("fulfillment_service", Order = -993)]
    public string? FulfillmentService { get; set; }

    /// <summary>
    /// The weight of the product variant in grams.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("grams", Order = -995)]
    public long? Grams { get; set; }

    /// <summary>
    /// The unique numeric identifier for one of the product's images.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-983)]
    [JsonProperty("image_id", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -983)]
    public long? ImageId { get; set; }

    /// <summary>
    /// Specifies whether or not Shopify tracks the number of items in stock for this product variant. Known values are 'blank' and 'shopify'.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("inventory_management", Order = -992)]
    public string? InventoryManagement { get; set; }

    /// <summary>
    /// Specifies whether or not customers are allowed to place an order for a product variant when it's out of stock. Known values are 'deny' and 'continue'.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("inventory_policy", Order = -994)]
    public string? InventoryPolicy { get; set; }

    /// <summary>
    /// The number of items in stock for this product variant.
    /// NOTE: After 2018-07-01, this field will be read-only in the Shopify API. Use the `InventoryLevelService` instead.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-984)]
    [JsonProperty("inventory_quantity", Order = -984)]
    public long? InventoryQuantity { get; set; }

    /// <summary>
    /// Custom properties that a shop owner can use to define product variants.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("option_values", Order = -999)]
    public IEnumerable<OptionValue>? OptionValues { get; set; }

    /// <summary>
    /// The order of the product variant in the list of product variants. 1 is the first position.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("position", Order = -996)]
    public int? Position { get; set; }

    /// <summary>
    /// The price of the product variant.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("price", Order = -991)]
    public decimal? Price { get; set; }

    /// <summary>
    /// Specifies whether or not a customer needs to provide a shipping address when placing an order for this product variant.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-986)]
    [JsonProperty("requires_shipping", Order = -986)]
    public bool? RequiresShipping { get; set; }

    /// <summary>
    /// A unique identifier for the product in the shop.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("sku", Order = -997)]
    public string? SKU { get; set; }

    /// <summary>
    /// Specifies whether or not a tax is charged when the product variant is sold.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-987)]
    [JsonProperty("taxable", Order = -987)]
    public bool? Taxable { get; set; }

    /// <summary>
    /// The title of the product variant.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("title", Order = -998)]
    public string? Title { get; set; }

    /// <summary>
    /// The date and time when the product variant was last modified. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-988)]
    [JsonProperty("updated_at", DefaultValueHandling = DefaultValueHandling.Ignore, Order = -988)]
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>
    /// The weight of the product variant in the unit system specified with weight_unit.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-982)]
    [JsonProperty("weight", Order = -982)]
    public decimal? Weight { get; set; }

    /// <summary>
    /// The unit system that the product variant's weight is measure in. The weight_unit can be either "g", "kg, "oz", or "lb".
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-981)]
    [JsonProperty("weight_unit", Order = -981)]
    public string? WeightUnit { get; set; }
}