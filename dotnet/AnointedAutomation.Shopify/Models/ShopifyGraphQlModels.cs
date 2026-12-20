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
    /// <summary>The serializer options for these models.</summary>
    public static class ShopifyGraphQlJson
    {
        /// <summary>Case-insensitive names, numbers allowed as strings.</summary>
        public static readonly JsonSerializerOptions Options = Create();

        /// <summary>Deserialize <paramref name="element"/> into <typeparamref name="T"/>; a JSON null gives default.</summary>
        public static T? Read<T>(JsonElement element) =>
            element.ValueKind == JsonValueKind.Null || element.ValueKind == JsonValueKind.Undefined
                ? default
                : element.Deserialize<T>(Options);

        private static JsonSerializerOptions Create()
        {
            JsonSerializerOptions o = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                NumberHandling = JsonNumberHandling.AllowReadingFromString,
            };
            o.MakeReadOnly(true);
            return o;
        }
    }

    /// <summary>Anything with a gid.</summary>
    public class ShopifyNode
    {
        /// <summary>The gid, e.g. gid://shopify/Product/1.</summary>
        public string? Id { get; set; }

        /// <summary>The numeric tail of <see cref="Id"/>, or null.</summary>
        public long? NumericId => ShopifyGid.ParseNumericIdInt64OrNull(Id);
    }

    /// <summary>A mutation userError.</summary>
    public sealed class ShopifyUserError
    {
        /// <summary>Error code, when the payload type has one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [Newtonsoft.Json.JsonProperty(Order = 2)]
        public string? Code { get; set; }

        /// <summary>Path to the offending input field.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [Newtonsoft.Json.JsonProperty(Order = 0)]
        public List<string>? Field { get; set; }

        /// <summary>Message.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [Newtonsoft.Json.JsonProperty(Order = 1)]
        public string? Message { get; set; }
    }

    /// <summary>A connection page: nodes plus pageInfo (reuses <see cref="ShopifyPageInfo"/>).</summary>
    public sealed class ShopifyConnection<T>
    {
        /// <summary>The items.</summary>
        public List<T>? Nodes { get; set; }

        /// <summary>Paging state.</summary>
        public ShopifyPageInfo PageInfo { get; set; }
    }

    /// <summary>MoneyV2.</summary>
    public sealed class ShopifyMoneyV2
    {
        /// <summary>Amount (decimal, read from Shopify's string).</summary>
        public decimal Amount { get; set; }

        /// <summary>ISO currency code.</summary>
        public string? CurrencyCode { get; set; }
    }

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

    /// <summary>Metafield.</summary>
    public sealed class ShopifyMetafield : ShopifyNode
    {
        /// <summary>Key.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        [Newtonsoft.Json.JsonProperty(Order = -999)]
        public string? Key { get; set; }
        /// <summary>Namespace.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        [Newtonsoft.Json.JsonProperty(Order = -1000)]
        public string? Namespace { get; set; }
        /// <summary>Type, e.g. single_line_text_field.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
        [Newtonsoft.Json.JsonProperty(Order = -998)]
        public string? Type { get; set; }
        /// <summary>Value as stored (JSON text for json types).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
        [Newtonsoft.Json.JsonProperty(Order = -997)]
        public string? Value { get; set; }
    }

    /// <summary>InventoryItem (as selected under a variant).</summary>
    public sealed class ShopifyInventoryItem : ShopifyNode
    {
        /// <summary>Whether Shopify tracks quantities.</summary>
        public bool? Tracked { get; set; }
    }

    /// <summary>ProductVariant.</summary>
    public sealed class ShopifyProductVariant : ShopifyNode
    {
        /// <summary>Compare-at price.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
        [Newtonsoft.Json.JsonProperty(Order = -997)]
        public decimal? CompareAtPrice { get; set; }
        /// <summary>Inventory item.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
        [Newtonsoft.Json.JsonProperty(Order = -995)]
        public ShopifyInventoryItem? InventoryItem { get; set; }
        /// <summary>Available quantity across locations.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
        [Newtonsoft.Json.JsonProperty(Order = -996)]
        public int? InventoryQuantity { get; set; }
        /// <summary>Price (Money scalar).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
        [Newtonsoft.Json.JsonProperty(Order = -998)]
        public decimal? Price { get; set; }
        /// <summary>SKU.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        [Newtonsoft.Json.JsonProperty(Order = -999)]
        public string? Sku { get; set; }
        /// <summary>Title.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        [Newtonsoft.Json.JsonProperty(Order = -1000)]
        public string? Title { get; set; }
    }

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

    /// <summary>Customer (read).</summary>
    public sealed class ShopifyCustomer : ShopifyNode
    {
        /// <summary>Lifetime spend.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
        [Newtonsoft.Json.JsonProperty(Order = -993)]
        public ShopifyMoneyV2? AmountSpent { get; set; }
        /// <summary>Created.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
        [Newtonsoft.Json.JsonProperty(Order = -992)]
        public DateTimeOffset? CreatedAt { get; set; }
        /// <summary>Email.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
        [Newtonsoft.Json.JsonProperty(Order = -998)]
        public string? Email { get; set; }
        /// <summary>First name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        [Newtonsoft.Json.JsonProperty(Order = -1000)]
        public string? FirstName { get; set; }
        /// <summary>Last name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        [Newtonsoft.Json.JsonProperty(Order = -999)]
        public string? LastName { get; set; }
        /// <summary>Note.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
        [Newtonsoft.Json.JsonProperty(Order = -996)]
        public string? Note { get; set; }
        /// <summary>Order count (UnsignedInt64, read from a string).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
        [Newtonsoft.Json.JsonProperty(Order = -994)]
        public long? NumberOfOrders { get; set; }
        /// <summary>Phone.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
        [Newtonsoft.Json.JsonProperty(Order = -997)]
        public string? Phone { get; set; }
        /// <summary>Tags.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
        [Newtonsoft.Json.JsonProperty(Order = -995)]
        public List<string>? Tags { get; set; }
        /// <summary>Updated.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
        [Newtonsoft.Json.JsonProperty(Order = -991)]
        public DateTimeOffset? UpdatedAt { get; set; }
    }

    /// <summary>Order line item.</summary>
    public sealed class ShopifyLineItem : ShopifyNode
    {
        /// <summary>Quantity.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        [Newtonsoft.Json.JsonProperty(Order = -999)]
        public int? Quantity { get; set; }
        /// <summary>SKU.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
        [Newtonsoft.Json.JsonProperty(Order = -998)]
        public string? Sku { get; set; }
        /// <summary>Title.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        [Newtonsoft.Json.JsonProperty(Order = -1000)]
        public string? Title { get; set; }
        /// <summary>Variant reference (null when deleted).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
        [Newtonsoft.Json.JsonProperty(Order = -997)]
        public ShopifyNode? Variant { get; set; }
    }

    /// <summary>Order (read only; money-moving mutations are out of scope).</summary>
    public sealed class ShopifyOrder : ShopifyNode
    {
        /// <summary>Cancelled, or null.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
        [Newtonsoft.Json.JsonProperty(Order = -997)]
        public DateTimeOffset? CancelledAt { get; set; }
        /// <summary>Created.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
        [Newtonsoft.Json.JsonProperty(Order = -998)]
        public DateTimeOffset? CreatedAt { get; set; }
        /// <summary>Customer reference.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
        [Newtonsoft.Json.JsonProperty(Order = -991)]
        public ShopifyNode? Customer { get; set; }
        /// <summary>Financial status, e.g. PAID.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
        [Newtonsoft.Json.JsonProperty(Order = -996)]
        public string? DisplayFinancialStatus { get; set; }
        /// <summary>Fulfillment status, e.g. FULFILLED.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
        [Newtonsoft.Json.JsonProperty(Order = -995)]
        public string? DisplayFulfillmentStatus { get; set; }
        /// <summary>Buyer email.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
        [Newtonsoft.Json.JsonProperty(Order = -999)]
        public string? Email { get; set; }
        /// <summary>Line items (first page).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
        [Newtonsoft.Json.JsonProperty(Order = -990)]
        public ShopifyConnection<ShopifyLineItem>? LineItems { get; set; }
        /// <summary>Name, e.g. #1001.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
        [Newtonsoft.Json.JsonProperty(Order = -1000)]
        public string? Name { get; set; }
        /// <summary>Note.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
        [Newtonsoft.Json.JsonProperty(Order = -993)]
        public string? Note { get; set; }
        /// <summary>Tags.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
        [Newtonsoft.Json.JsonProperty(Order = -994)]
        public List<string>? Tags { get; set; }
        /// <summary>Current total.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
        [Newtonsoft.Json.JsonProperty(Order = -992)]
        public ShopifyMoneyBag? TotalPriceSet { get; set; }
    }

    /// <summary>A payload that carries only userErrors (tagsAdd, tagsRemove, productVariantsBulkUpdate,
    /// inventorySetQuantities).</summary>
    public class ShopifyUserErrorsPayload
    {
        /// <summary>userErrors (empty when the mutation applied).</summary>
        public List<ShopifyUserError>? UserErrors { get; set; }
    }

    /// <summary>metafieldsSet payload.</summary>
    public sealed class ShopifyMetafieldsSetPayload : ShopifyUserErrorsPayload
    {
        /// <summary>The written metafields.</summary>
        public List<ShopifyMetafield>? Metafields { get; set; }
    }

    /// <summary>productUpdate / productSet payload.</summary>
    public sealed class ShopifyProductPayload : ShopifyUserErrorsPayload
    {
        /// <summary>The product.</summary>
        public ShopifyProduct? Product { get; set; }
    }

    /// <summary>customerUpdate payload.</summary>
    public sealed class ShopifyCustomerPayload : ShopifyUserErrorsPayload
    {
        /// <summary>The customer.</summary>
        public ShopifyCustomer? Customer { get; set; }
    }

    /// <summary>inventoryActivate payload.</summary>
    public sealed class ShopifyInventoryActivatePayload : ShopifyUserErrorsPayload
    {
        /// <summary>The activated level.</summary>
        public ShopifyNode? InventoryLevel { get; set; }
    }
}
