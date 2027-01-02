// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//
// Response models for the publishing, selling plan and fulfillment order operations. Every field is optional because a
// query selects only what it needs.

using System.Collections.Generic;

namespace AnointedAutomation.Shopify.GraphQL.Models
{
    /// <summary>A resourcePublicationsV2 entry: whether the resource is published on a publication.</summary>
    public sealed class ShopifyResourcePublication
    {
        /// <summary>True when published; null when the query did not select it.</summary>
        public bool? IsPublished { get; set; }

        /// <summary>The publication (sales channel).</summary>
        public ShopifyNode? Publication { get; set; }
    }
}
