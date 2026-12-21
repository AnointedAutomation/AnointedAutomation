// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing a Shopify event.
/// </summary>
public class Event : ShopifyObject
{
    /// <summary>
    /// Refers to a certain event and its resources.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("arguments", Order = -1000)]
    public IEnumerable<object>? Arguments { get; set; }

    /// <summary>
    /// Undocumented by Shopify
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("author", Order = -992)]
    public string? Author { get; set; }

    /// <summary>
    /// A text field containing information about the event.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("body", Order = -999)]
    public string? Body { get; set; }

    /// <summary>
    /// The date and time when the event was created.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("created_at", Order = -998)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// Human readable text that describes the event (may contain limited HTML formatting).
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("message", Order = -996)]
    public string? Message { get; set; }

    /// <summary>
    /// A relative URL to the resource the event is for (may be null)
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("path", Order = -997)]
    public string? Path { get; set; }

    /// <summary>
    /// The id of the resource that generated the event.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("subject_id", Order = -995)]
    public long? SubjectId { get; set; }

    /// <summary>
    /// The type of the resource that generated the event.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("subject_type", Order = -994)]
    public string? SubjectType { get; set; }

    /// <summary>
    /// The type of event that took place.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("verb", Order = -993)]
    public string? Verb { get; set; }
}