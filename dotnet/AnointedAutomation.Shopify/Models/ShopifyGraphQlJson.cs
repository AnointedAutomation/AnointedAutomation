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
}
