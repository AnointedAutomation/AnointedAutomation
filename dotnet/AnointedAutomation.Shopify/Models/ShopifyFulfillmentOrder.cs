// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//
// Response models for the publishing, selling plan and fulfillment order operations. Every field is optional because a
// query selects only what it needs.

using System.Collections.Generic;

namespace AnointedAutomation.Shopify.GraphQL.Models
{

    /// <summary>A fulfillment order.</summary>
    public sealed class ShopifyFulfillmentOrder : ShopifyNode
    {
        /// <summary>Line items (first page).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
        [Newtonsoft.Json.JsonProperty(Order = -997)]
        public ShopifyConnection<ShopifyFulfillmentOrderLineItem>? LineItems { get; set; }

        /// <summary>Request status, e.g. UNSUBMITTED.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        [Newtonsoft.Json.JsonProperty(Order = -999)]
        public string? RequestStatus { get; set; }

        /// <summary>Status, e.g. OPEN, CLOSED.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        [Newtonsoft.Json.JsonProperty(Order = -1000)]
        public string? Status { get; set; }

        /// <summary>Actions currently allowed.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
        [Newtonsoft.Json.JsonProperty(Order = -998)]
        public List<ShopifySupportedAction>? SupportedActions { get; set; }
    }
}
