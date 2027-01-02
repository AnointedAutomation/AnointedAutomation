// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//
// Response models for the publishing, selling plan and fulfillment order operations. Every field is optional because a
// query selects only what it needs.

using System.Collections.Generic;

namespace AnointedAutomation.Shopify.GraphQL.Models
{

    /// <summary>A selling plan group with its plan ids and first product.</summary>
    public sealed class ShopifySellingPlanGroup : ShopifyNode
    {
        /// <summary>Products (first page).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        [Newtonsoft.Json.JsonProperty(Order = -999)]
        public ShopifyConnection<ShopifyProduct>? Products { get; set; }

        /// <summary>Plans (first page).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        [Newtonsoft.Json.JsonProperty(Order = -1000)]
        public ShopifyConnection<ShopifyNode>? SellingPlans { get; set; }
    }
}
