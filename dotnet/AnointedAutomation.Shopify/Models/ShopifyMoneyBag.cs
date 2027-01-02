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

    /// <summary>MoneyBag: shop and presentment currency.</summary>
    public sealed class ShopifyMoneyBag
    {
        /// <summary>In the buyer's currency.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        public ShopifyMoneyV2? PresentmentMoney { get; set; }

        /// <summary>In the shop's currency.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        public ShopifyMoneyV2? ShopMoney { get; set; }
    }
}
