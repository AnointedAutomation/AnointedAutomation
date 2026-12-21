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
    /// An application-dependant, comma separated list of permissions associated with the token.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("access_scope", Order = -999)]
    public string? AccessScope { get; set; }
    /// <summary>
    /// The issued public access token.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("access_token", Order = -1000)]
    public string? AccessToken { get; set; }

    /// <summary>
    /// The date and time when the public access token was created. The API returns this value in ISO 8601 format.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("created_at", Order = -998)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// An arbitrary title for each token determined by the developer/application, used for reference purposes.
    /// No constraint on uniqueness.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("title", Order = -997)]
    public string? Title { get; set; }
}