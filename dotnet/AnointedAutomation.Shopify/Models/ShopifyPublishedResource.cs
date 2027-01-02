// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//
// Response models for the publishing, selling plan and fulfillment order operations. Every field is optional because a
// query selects only what it needs.

using System.Collections.Generic;

namespace AnointedAutomation.Shopify.GraphQL.Models
{

    /// <summary>A product with only its publications (the product id is read, nothing else).</summary>
    public sealed class ShopifyPublishedResource : ShopifyNode
    {
        /// <summary>Publications (first page).</summary>
        public ShopifyResourcePublicationConnection? ResourcePublicationsV2 { get; set; }
    }
}
