// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing a Shopify order risk.
/// </summary>
public class OrderRisk : ShopifyObject
{
    /// <summary>
    /// Use this flag when a fraud check is accompanied with a call to the Orders API to cancel the order. This will indicate to the merchant that this risk was severe enough to force cancellation of the order.
    /// Note: Setting this parameter does not cancel the order. This must be done by the Orders API.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("cause_cancel", Order = -1000)]
    public bool? CauseCancel { get; set; }

    /// <summary>
    /// The ID of the checkout that the order risk belongs to.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("checkout_id", Order = -999)]
    public long? CheckoutId { get; set; }

    /// <summary>
    /// States whether or not the risk is displayed. Valid values are "true" or "false".
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("display", Order = -998)]
    public bool? Display { get; set; }

    /// <summary>
    /// A message that should be displayed to the merchant to indicate the results of the fraud check.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("message", Order = -996)]
    public string? Message { get; set; }

    /// <summary>
    /// The id of the order the order risk belongs to
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("order_id", Order = -997)]
    public long? OrderId { get; set; }

    /// <summary>
    /// The recommended action given to the merchant. Known values are 'cancel', 'investigate' and 'accept'.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("recommendation", Order = -995)]
    public string? Recommendation { get; set; }

    /// <summary>
    /// A number between 0 and 1 indicating percentage likelihood of being fraud.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("score", Order = -994)]
    public decimal? Score { get; set; }

    /// <summary>
    /// This indicates the source of the risk assessment. Known values are 'External', 'Internal' and 'Gateway'.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("source", Order = -993)]
    public string? Source { get; set; }
}