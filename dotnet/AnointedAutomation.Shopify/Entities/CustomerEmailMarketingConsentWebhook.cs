// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>
/// Payload for webhook customers_email_marketing_consent/update
/// https://shopify.dev/docs/api/admin-rest/2023-07/resources/webhook#event-topics-customers-marketing-consent-update
/// </summary>
public class CustomerEmailMarketingConsentWebhook : ShopifyObject
{
    /// <summary>Gets or sets the customer ID.</summary>
    [JsonProperty("customer_id")]
    public long? CustomerId { get; set; }

    /// <summary>Gets or sets the email address.</summary>
    [JsonProperty("email_address")]
    public string? EmailAddress { get; set; }

    /// <summary>Gets or sets the email marketing consent.</summary>
    [JsonProperty("email_marketing_consent")]
    public CustomerEmailMarketingConsent? EmailMarketingConsent { get; set; }
}