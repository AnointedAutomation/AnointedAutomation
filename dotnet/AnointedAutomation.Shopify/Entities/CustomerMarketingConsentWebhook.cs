// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>
/// Payload for webhook customers_marketing_consent/update
/// https://shopify.dev/docs/api/admin-rest/2023-07/resources/webhook#event-topics-customers-marketing-consent-update
/// </summary>
public class CustomerMarketingConsentWebhook : ShopifyObject
{
    /// <summary>Gets or sets the phone.</summary>
    [JsonProperty("phone")]
    public string? Phone { get; set; }

    /// <summary>Gets or sets the SMS marketing consent.</summary>
    [JsonProperty("sms_marketing_consent")]
    public CustomerSmsMarketingConsent? SmsMarketingConsent { get; set; }
}