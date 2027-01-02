// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//
// Typed builders for the repeated non-money publishing, selling plan and fulfillment order operations: publishablePublish,
// publishableUnpublish, resourcePublicationsV2 reads for products and collections, sellingPlanGroupCreate / Update /
// Delete, and the order fulfillment orders read. Each builder pins its exact query text (tests assert it byte for byte).
// Out of scope on purpose: orderCancel, refundCreate, orderCapture, orderEdit*, draftOrderCreate, transactions (money paths).
// Schema target: 2026-10. publishablePublish / publishableUnpublish accept ONLY Publication gids.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using AnointedAutomation.Shopify.GraphQL.Models;

namespace AnointedAutomation.Shopify.Operations
{
    /// <summary>One PublicationInput: the Publication gid.</summary>
    public sealed record ShopifyPublicationInput(
        [property: JsonPropertyName("publicationId")] string PublicationId);
}
