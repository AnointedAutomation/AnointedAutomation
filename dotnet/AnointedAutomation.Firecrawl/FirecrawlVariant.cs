// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json;

namespace AnointedAutomation.Firecrawl
{
    /// <summary>One product option combination.</summary>
    /// <param name="Id">The provider variant id, when present.</param>
    /// <param name="Sku">The variant SKU, when present.</param>
    /// <param name="Values">The option values, when present.</param>
    /// <param name="Price">The variant price, when present.</param>
    /// <param name="Sale">The sale details, when present.</param>
    /// <param name="Availability">The stock state, when present.</param>
    /// <param name="Title">The variant title, when present.</param>
    /// <param name="Gtin">The GTIN, when present.</param>
    [method: System.Text.Json.Serialization.JsonConstructor]
    public sealed record FirecrawlVariant(string? Id, string? Sku, Dictionary<string, JsonElement>? Values,
        FirecrawlPrice? Price, FirecrawlSale? Sale, FirecrawlAvailability? Availability, string? Title = null, string? Gtin = null)
    {
        /// <summary>Creates a variant with only an identifier and SKU.</summary>
        public FirecrawlVariant(string? Id, string? Sku)
            : this(Id, Sku, null, null, null, null, null, null)
        {
        }
    }
}
