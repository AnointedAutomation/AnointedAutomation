// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>
/// Sent via the shop/redacted GDPR webhook, indicating that you should purge the shop's data from your systems.
/// </summary>
public class ShopRedactedWebhook
{
    /// <summary>
    /// The shop's *.myshopify.com domain.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("shop_domain", Order = 1)]
    public string? ShopDomain { get; set; }

    /// <summary>
    /// The shop's id.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("shop_id", Order = 0)]
    public long ShopId { get; set; }
}