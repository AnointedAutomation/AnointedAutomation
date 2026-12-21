// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify policy.</summary>
public class Policy
{
    /// <summary>
    /// The content of the policy.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("body", Order = 1)]
    public string? Body { get; set; }

    /// <summary>
    /// The date and time when the policy was created.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("created_at", Order = 3)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// The name of the policy.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("title", Order = 0)]
    public string? Title { get; set; }

    /// <summary>
    /// The date and time when the policy was last modified.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(4)]
    [JsonProperty("updated_at", Order = 4)]
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>
    /// The public URL to policy.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("url", Order = 2)]
    public string? Url { get; set; }
}