// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify customer.</summary>
public class Customer : ShopifyObject
{
    /// <summary>
    /// A list of addresses for the customer.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1000)]
    [JsonProperty("addresses", Order = -1000)]
    public IEnumerable<Address>? Addresses { get; set; }

    /// <summary>
    /// The date and time when the customer was created.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-999)]
    [JsonProperty("created_at", Order = -999)]
    public DateTimeOffset? CreatedAt { get; set; }

    /// <summary>
    /// Currency used for customer's last order
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-998)]
    [JsonProperty("currency", Order = -998)]
    public string? Currency { get; set; }

    /// <summary>
    /// The default address for the customer.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-997)]
    [JsonProperty("default_address", Order = -997)]
    public Address? DefaultAddress { get; set; }

    /// <summary>
    /// The email address of the customer.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-996)]
    [JsonProperty("email", Order = -996)]
    public string? Email { get; set; }

    /// <summary>
    /// The marketing consent information when the customer consented to receiving marketing material by email. The email property is required to create a customer with email consent information and to update a customer for email consent that doesn't have an email recorded.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-978)]
    [JsonProperty("email_marketing_consent", Order = -978)]
    public CustomerEmailMarketingConsent? EmailMarketingConsent { get; set; }

    /// <summary>
    /// The customer's first name.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-995)]
    [JsonProperty("first_name", Order = -995)]
    public string? FirstName { get; set; }

    /// <summary>
    /// The customer's last name.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-993)]
    [JsonProperty("last_name", Order = -993)]
    public string? LastName { get; set; }

    /// <summary>
    /// The id of the customer's last order.
    /// **Note**: this value is deprecated specifically when the customer is returned using the Orders API. In that case, the value will always be null. The property is still available via the Customers API.
    /// </summary>
    /// <remarks>Property can be null or longer than max int32 value. Set to nullable long instead.</remarks>
    [System.Text.Json.Serialization.JsonPropertyOrder(-992)]
    [JsonProperty("last_order_id", Order = -992)]
    public long? LastOrderId { get; set; }

    /// <summary>
    /// The name of the customer's last order. This is directly related to the Order's name field.
    /// **Note**: this value is deprecated specifically when the customer is returned using the Orders API. In that case, the value will always be null. The property is still available via the Customers API.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-991)]
    [JsonProperty("last_order_name", Order = -991)]
    public string? LastOrderName { get; set; }

    /// <summary>
    /// Additional metadata about the <see cref="Customer"/>. Note: This is not naturally returned with a <see cref="Customer"/> response, as
    /// Shopify will not return <see cref="Customer"/> metafields unless specified. Instead, you need to query metafields through the Shopify metafields API.
    /// Uses include: Creating, updating, and deserializing webhook bodies that include them.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-979)]
    [JsonProperty("metafields", Order = -979)]
    public IEnumerable<MetaField>? Metafields { get; set; }

    /// <summary>
    /// The customer's identifier used with Multipass login
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-994)]
    [JsonProperty("multipass_identifier", Order = -994)]
    public string? MultipassIdentifier { get; set; }

    /// <summary>
    /// A note about the customer.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-990)]
    [JsonProperty("note", Order = -990)]
    public string? Note { get; set; }

    /// <summary>
    /// The number of orders associated with this customer.
    /// **Note**: this value is deprecated specifically when the customer is returned using the Orders API. In that case, the value will always be null. The property is still available via the Customers API.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-989)]
    [JsonProperty("orders_count", Order = -989)]
    public int? OrdersCount { get; set; }

    /// <summary>
    /// The phone number for the customer. Valid formats can be of different types, for example:
    ///
    /// 6135551212
    ///
    /// +16135551212
    ///
    /// 555-1212
    ///
    /// (613)555-1212
    ///
    /// +1 613-555-1212
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-988)]
    [JsonProperty("phone", Order = -988)]
    public string? Phone { get; set; }

    /// <summary>
    /// The marketing consent information when the customer consented to receiving marketing material by SMS. The phone property is required to create a customer with SMS consent information and to perform an SMS update on a customer that doesn't have a phone number recorded.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-980)]
    [JsonProperty("sms_marketing_consent", Order = -980)]
    public CustomerSmsMarketingConsent? SmsMarketingConsent { get; set; }

    /// <summary>
    /// The state of the customer in a shop. Valid values are 'disabled', 'decline', 'invited' and 'enabled'.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-987)]
    [JsonProperty("state", Order = -987)]
    public string? State { get; set; }

    /// <summary>
    /// Tags are additional short descriptors formatted as a string of comma-separated values.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-986)]
    [JsonProperty("tags", Order = -986)]
    public string? Tags { get; set; }

    /// <summary>
    /// Indicates whether the customer should be charged taxes when placing orders.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-985)]
    [JsonProperty("tax_exempt", Order = -985)]
    public bool? TaxExempt { get; set; }

    /// <summary>
    /// Whether the customer is exempt from paying specific taxes on their order. Canadian taxes only
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-984)]
    [JsonProperty("tax_exemptions", Order = -984)]
    public string[]? TaxExemptions { get; set; }

    /// <summary>
    /// The total amount of money that the customer has spent at the shop.
    /// **Note**: this value is deprecated specifically when the customer is returned using the Orders API. In that case, the value will always be null. The property is still available via the Customers API.
    /// </summary>
    /// <remarks>The Shopify API actually returns this value as a string, but Json.Net can automatically convert to decimal.</remarks>
    [System.Text.Json.Serialization.JsonPropertyOrder(-983)]
    [JsonProperty("total_spent", Order = -983)]
    public decimal? TotalSpent { get; set; }

    /// <summary>
    /// The date and time when the customer information was updated.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-982)]
    [JsonProperty("updated_at", Order = -982)]
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>
    /// States whether or not the email address has been verified.
    /// </summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-981)]
    [JsonProperty("verified_email", Order = -981)]
    public bool? VerifiedEmail { get; set; }
}