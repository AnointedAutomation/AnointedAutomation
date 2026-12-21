// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using System.Collections.Generic;
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify draft order invoice.</summary>
public class DraftOrderInvoice
{
    /// <summary>Gets or sets the bcc.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("bcc", Order = 2)]
    public IEnumerable<string>? BCC { get; set; }

    /// <summary>Gets or sets the custom message.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(4)]
    [JsonProperty("custom_message", Order = 4)]
    public string? CustomMessage { get; set; }

    /// <summary>Gets or sets the from.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("from", Order = 1)]
    public string? From { get; set; }

    /// <summary>Gets or sets the subject.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("subject", Order = 3)]
    public string? Subject { get; set; }

    /// <summary>Gets or sets the to.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("to", Order = 0)]
    public string? To { get; set; }
}