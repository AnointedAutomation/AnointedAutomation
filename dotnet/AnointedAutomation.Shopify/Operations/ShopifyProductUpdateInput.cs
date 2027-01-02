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

    /// <summary>ProductUpdateInput (common fields; null fields are not sent).</summary>
    public sealed class ShopifyProductUpdateInput
    {
        /// <summary>Description HTML.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [Newtonsoft.Json.JsonProperty(Order = 3)]
        [JsonPropertyName("descriptionHtml"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? DescriptionHtml { get; init; }
        /// <summary>Handle.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        [JsonPropertyName("handle"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Handle { get; init; }
        /// <summary>Product gid (required).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        [JsonPropertyName("id")] public string? Id { get; init; }
        /// <summary>Product type.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        [Newtonsoft.Json.JsonProperty(Order = 5)]
        [JsonPropertyName("productType"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? ProductType { get; init; }
        /// <summary>ACTIVE, ARCHIVED, DRAFT.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        [Newtonsoft.Json.JsonProperty(Order = 6)]
        [JsonPropertyName("status"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Status { get; init; }
        /// <summary>Replaces ALL tags (use TagsAdd / TagsRemove to change some).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        [Newtonsoft.Json.JsonProperty(Order = 7)]
        [JsonPropertyName("tags"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public IReadOnlyList<string>? Tags { get; init; }
        /// <summary>Title.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        [JsonPropertyName("title"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Title { get; init; }
        /// <summary>Vendor.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        [Newtonsoft.Json.JsonProperty(Order = 4)]
        [JsonPropertyName("vendor"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Vendor { get; init; }
    }
}
