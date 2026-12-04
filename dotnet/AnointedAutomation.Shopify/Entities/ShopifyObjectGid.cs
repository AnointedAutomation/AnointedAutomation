// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify shopify object GID.</summary>
public class ShopifyObjectGid
{
    //The GraphQL ID of the object
    /// <summary>Gets or sets the admin graph qlapi ID.</summary>
    [JsonProperty("admin_graphql_api_id")]
    public string? AdminGraphQLAPIId { get; set; }
}