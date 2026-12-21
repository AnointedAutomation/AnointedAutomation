// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify storefront access token.</summary>
public class StorefrontAccessToken : ShopifyObject
{
    /// <summary>
    /// The issued public access token.
    /// </summary>
    [JsonProperty("access_token")]
    public string? AccessToken { get; set; }
        
    /// <summary>
    /// An application-dependant, comma separated list of permissions associated with the token.
    /// </summary>
    [JsonProperty("access_scope")]
    public string? AccessScope { get; set; }
        
    /// <summary>
    /// The date and time when the public access token was created. The API returns this value in ISO 8601 format.
    /// </summary>
    [JsonProperty("created_at")]
    public DateTimeOffset? CreatedAt { get; set; }
        
    /// <summary>
    /// An arbitrary title for each token determined by the developer/application, used for reference purposes.
    /// No constraint on uniqueness.
    /// </summary>
    [JsonProperty("title")]
    public string? Title { get; set; }
}