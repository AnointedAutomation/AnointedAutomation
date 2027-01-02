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

    /// <summary>Product.</summary>
    public sealed class ShopifyProduct : ShopifyNode
    {
        /// <summary>Created.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
        [Newtonsoft.Json.JsonProperty(Order = -993)]
        public DateTimeOffset? CreatedAt { get; set; }
        /// <summary>Description HTML.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
        [Newtonsoft.Json.JsonProperty(Order = -994)]
        public string? DescriptionHtml { get; set; }
        /// <summary>Handle.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        [Newtonsoft.Json.JsonProperty(Order = -999)]
        public string? Handle { get; set; }
        /// <summary>Metafields (first page).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
        [Newtonsoft.Json.JsonProperty(Order = -990)]
        public ShopifyConnection<ShopifyMetafield>? Metafields { get; set; }
        /// <summary>Product type.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
        [Newtonsoft.Json.JsonProperty(Order = -996)]
        public string? ProductType { get; set; }
        /// <summary>ACTIVE, ARCHIVED, DRAFT, UNLISTED.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
        [Newtonsoft.Json.JsonProperty(Order = -998)]
        public string? Status { get; set; }
        /// <summary>Tags.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
        [Newtonsoft.Json.JsonProperty(Order = -995)]
        public List<string>? Tags { get; set; }
        /// <summary>Title.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        [Newtonsoft.Json.JsonProperty(Order = -1000)]
        public string? Title { get; set; }
        /// <summary>Updated.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
        [Newtonsoft.Json.JsonProperty(Order = -992)]
        public DateTimeOffset? UpdatedAt { get; set; }
        /// <summary>Variants (first page).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
        [Newtonsoft.Json.JsonProperty(Order = -991)]
        public ShopifyConnection<ShopifyProductVariant>? Variants { get; set; }
        /// <summary>Vendor.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
        [Newtonsoft.Json.JsonProperty(Order = -997)]
        public string? Vendor { get; set; }
    }
}
