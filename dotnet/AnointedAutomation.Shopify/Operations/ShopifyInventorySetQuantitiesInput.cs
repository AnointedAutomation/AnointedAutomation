// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
//
// Typed builders for the most repeated NON-money Admin GraphQL operations: tags, metafields, product and variant
// updates, productSet, customerUpdate, inventory activate / set quantities, and product / order / customer reads.
// Each builder pins its exact query text (tests assert it byte for byte) and returns a ShopifyOperation<T> that
// ExecuteAsync runs through ShopifyGraphQlClient and deserializes into the Models types.
// Schema target: 2026-10. Version caveats (stores pinned to an older Admin API version):
//   - productUpdate(product: ProductUpdateInput) needs 2024-10 or newer (older versions only take input: ProductInput).
//   - @idempotent is accepted from 2026-01 and REQUIRED for inventoryActivate / inventorySetQuantities from 2026-04.
//   - InventoryQuantityInput.changeFromQuantity (compare-and-set) replaces ignoreCompareQuantity from 2026-04; it is
//     always sent (null = no compare).
// Out of scope on purpose: orderCancel, refundCreate, orderCapture, orderEdit*, draftOrderCreate (money paths).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Shopify.GraphQL;
using AnointedAutomation.Shopify.GraphQL.Models;

namespace AnointedAutomation.Shopify.Operations
{

    /// <summary>InventorySetQuantitiesInput.</summary>
    public sealed record ShopifyInventorySetQuantitiesInput(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("reason")] string Reason,
        [property: JsonPropertyName("referenceDocumentUri"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ReferenceDocumentUri,
        [property: JsonPropertyName("quantities")] IReadOnlyList<ShopifyInventoryQuantityInput> Quantities);
}
