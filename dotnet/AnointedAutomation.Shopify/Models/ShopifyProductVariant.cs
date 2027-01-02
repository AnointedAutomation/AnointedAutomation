// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//
// Hand-written System.Text.Json response models for the typed operations (ShopifyCatalogOperations). Every field is
// optional because a query selects only what it needs; read them with ShopifyGraphQlJson.Options (case-insensitive,
// numbers from strings, since Shopify sends Money and UnsignedInt64 as strings). Ids stay gid strings; NumericId reuses
// ShopifyGid. The REST POCOs in AnointedAutomation.Shopify are untouched.

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using AnointedAutomation.Shopify.GraphQL;

namespace AnointedAutomation.Shopify.GraphQL.Models
{

    /// <summary>ProductVariant.</summary>
    public sealed class ShopifyProductVariant : ShopifyNode
    {
        /// <summary>Compare-at price.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
        [Newtonsoft.Json.JsonProperty(Order = -997)]
        public decimal? CompareAtPrice { get; set; }
        /// <summary>Inventory item.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
        [Newtonsoft.Json.JsonProperty(Order = -995)]
        public ShopifyInventoryItem? InventoryItem { get; set; }
        /// <summary>Available quantity across locations.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
        [Newtonsoft.Json.JsonProperty(Order = -996)]
        public int? InventoryQuantity { get; set; }
        /// <summary>Price (Money scalar).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
        [Newtonsoft.Json.JsonProperty(Order = -998)]
        public decimal? Price { get; set; }
        /// <summary>SKU.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        [Newtonsoft.Json.JsonProperty(Order = -999)]
        public string? Sku { get; set; }
        /// <summary>Title.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        [Newtonsoft.Json.JsonProperty(Order = -1000)]
        public string? Title { get; set; }
    }
}
