// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using AnointedAutomation.Shopify.Converters;
using System;

namespace AnointedAutomation.Shopify;

/// <summary>
/// An object representing a recurring application charge (i.e. a monthly subscription to your Shopify application).
/// </summary>
public class RecurringCharge : ShopifyObject
{
    /// <summary>
    /// The date and time when the customer activated the <see cref="RecurringCharge"/>. Will be null if the charge
    /// has not been activated.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("activated_on", Order = -1000)]
    public DateTimeOffset? ActivatedOn { get; set; }

    /// <summary>
    /// The date and time when the customer will be billed. Will be null if the charge has not been activated by the customer.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("billing_on", Order = -999)]
    public DateTimeOffset? BillingOn { get; set; }

    /// <summary>
    /// The date and time when the customer cancelled their recurring application charge. Will be null if the charge has not
    /// been cancelled.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("cancelled_on", Order = -997)]
    public DateTimeOffset? CancelledOn { get; set; }

    /// <summary>
    /// The capped amount is the limit a customer can be charged for usage based billing.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("capped_amount", Order = -998)]
    public decimal? CappedAmount { get; set; }

    /// <summary>
    /// The URL that the customer should be sent to, to accept or decline the recurring application charge.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("confirmation_url", Order = -996)]
    public string? ConfirmationUrl { get; set; }

    /// <summary>
    /// The date and time when the recurring application charge was created.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("created_at", Order = -995)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// The name of the recurring application charge.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("name", Order = -994)]
    public string? Name { get; set; }

    /// <summary>
    /// The price of the recurring application charge.
    /// </summary>
    /// <remarks>Shopify returns this as a string, but JSON.net should be able to convert it to a decimal.</remarks>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("price", Order = -993)]
    public decimal? Price { get; set; }

    /// <summary>
    /// The URL the customer is sent to once they accept/decline a charge.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("return_url", Order = -992)]
    public string? ReturnUrl { get; set; }

    /// <summary>
    ///  Known values are 'pending', 'accepted', 'active', 'cancelled', 'declined' and 'expired'.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("status", Order = -991)]
    public string? Status { get; set; }

    /// <summary>
    /// States the terms and conditions of usage based billing charges. Must be present in order to create usage charges. These are presented to the merchant when they approve the usage charges for your app.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("terms", Order = -990)]
    public string? Terms { get; set; }

    /// <summary>
    /// States whether or not the application charge is a test transaction.
    /// </summary>
    /// <remarks>Valid values are 'true' or null. Needs a special converter to convert null to false and vice-versa.</remarks>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("test", NullValueHandling = NullValueHandling.Include, Order = -989), JsonConverter(typeof(FalseToNullConverter))]
    public bool? Test { get; set; }

    /// <summary>
    /// Number of days that the customer is eligible for a free trial.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-988)]
    [JsonProperty("trial_days", Order = -988)]
    public int? TrialDays { get; set; }

    /// <summary>
    /// The date and time when the free trial ends. Will be null if the charge has not been accepted.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-987)]
    [JsonProperty("trial_ends_on", Order = -987)]
    public DateTimeOffset? TrialEndsOn { get; set; }

    /// <summary>
    /// The date and time when the recurring application charge was last updated.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-986)]
    [JsonProperty("updated_at", Order = -986)]
    public DateTimeOffset? UpdatedAt { get; set; }
}