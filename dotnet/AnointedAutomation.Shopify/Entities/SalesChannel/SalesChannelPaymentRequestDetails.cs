// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify sales channel payment request details.</summary>
public class SalesChannelPaymentRequestDetails
{
    /// <summary>Gets or sets the IP address.</summary>
    [JsonProperty("ip_address")]
    public string? IpAddress { get; set; }

    /// <summary>Gets or sets the accept language.</summary>
    [JsonProperty("accept_language")]
    public string? AcceptLanguage { get; set; }

    /// <summary>Gets or sets the user agent.</summary>
    [JsonProperty("user_agent")]
    public string? UserAgent { get; set; }
}