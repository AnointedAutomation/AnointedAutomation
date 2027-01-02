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

    /// <summary>Anything with a gid.</summary>
    public class ShopifyNode
    {
        /// <summary>The gid, e.g. gid://shopify/Product/1.</summary>
        public string? Id { get; set; }

        /// <summary>The numeric tail of <see cref="Id"/>, or null.</summary>
        public long? NumericId => ShopifyGid.ParseNumericIdInt64OrNull(Id);
    }
}
