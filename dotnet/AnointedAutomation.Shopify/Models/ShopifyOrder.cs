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

    /// <summary>Order (read only; money-moving mutations are out of scope).</summary>
    public sealed class ShopifyOrder : ShopifyNode
    {
        /// <summary>Cancelled, or null.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
        [Newtonsoft.Json.JsonProperty(Order = -997)]
        public DateTimeOffset? CancelledAt { get; set; }
        /// <summary>Created.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
        [Newtonsoft.Json.JsonProperty(Order = -998)]
        public DateTimeOffset? CreatedAt { get; set; }
        /// <summary>Customer reference.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
        [Newtonsoft.Json.JsonProperty(Order = -991)]
        public ShopifyNode? Customer { get; set; }
        /// <summary>Financial status, e.g. PAID.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
        [Newtonsoft.Json.JsonProperty(Order = -996)]
        public string? DisplayFinancialStatus { get; set; }
        /// <summary>Fulfillment status, e.g. FULFILLED.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
        [Newtonsoft.Json.JsonProperty(Order = -995)]
        public string? DisplayFulfillmentStatus { get; set; }
        /// <summary>Buyer email.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        [Newtonsoft.Json.JsonProperty(Order = -999)]
        public string? Email { get; set; }
        /// <summary>Line items (first page).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
        [Newtonsoft.Json.JsonProperty(Order = -990)]
        public ShopifyConnection<ShopifyLineItem>? LineItems { get; set; }
        /// <summary>Name, e.g. #1001.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        [Newtonsoft.Json.JsonProperty(Order = -1000)]
        public string? Name { get; set; }
        /// <summary>Note.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
        [Newtonsoft.Json.JsonProperty(Order = -993)]
        public string? Note { get; set; }
        /// <summary>Tags.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
        [Newtonsoft.Json.JsonProperty(Order = -994)]
        public List<string>? Tags { get; set; }
        /// <summary>Current total.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
        [Newtonsoft.Json.JsonProperty(Order = -992)]
        public ShopifyMoneyBag? TotalPriceSet { get; set; }
    }
}
