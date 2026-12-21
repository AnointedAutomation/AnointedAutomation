// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System.Collections.Generic;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify customer invite.</summary>
public class CustomerInvite : ShopifyObject
{
    /// <summary>
    /// blind copy addresses
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("bcc", Order = -996)]
    public IEnumerable<string>? Bcc { get; set; }

    /// <summary>
    /// a custom message to include
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("custom_message", Order = -997)]
    public string? CustomMessage { get; set; }

    /// <summary>
    /// The sender of the email
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("from", Order = -999)]
    public string? From { get; set; }

    /// <summary>
    /// the subject
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("subject", Order = -998)]
    public string? Subject { get; set; }

    /// <summary>
    /// The email address of the customer to be invited
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("to", Order = -1000)]
    public string? To { get; set; }

}