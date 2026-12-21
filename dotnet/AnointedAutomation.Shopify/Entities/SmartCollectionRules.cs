// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An entity representing a Shopify Smart Collection Rule.
/// </summary>
public class SmartCollectionRules
{
    /// <summary>
    /// The properties of a product that can be used to to populate a collection.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(2)]
    [JsonProperty("column", Order = 2)]
    public string? Column { get; set; }

    /// <summary>
    /// Select products for a collection using a condition. Conditions are either strings or numbers, depending on the relation.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(1)]
    [JsonProperty("condition", Order = 1)]
    public string? Condition { get; set; }

    /// <summary>
    /// The id of the object that points to additional attributes for the collection rule. This is only required when using metafield definition rules.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(3)]
    [JsonProperty("condition_object_id", Order = 3)]
    public long? ConditionObjectId { get; set; }

    /// <summary>
    /// The relationship between the column choice, and the condition.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(0)]
    [JsonProperty("relation", Order = 0)]
    public string? Relation { get; set; }
}