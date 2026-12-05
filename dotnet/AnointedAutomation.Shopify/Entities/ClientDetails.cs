// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Derived from ShopifySharp (https://github.com/nozzlegear/ShopifySharp), Copyright (c) 2015 Joshua Harms, MIT License.
// Adapted by Anointed Automation Corporation. See THIRD-PARTY-NOTICES.md.
using Newtonsoft.Json;

namespace AnointedAutomation.Shopify;

/// <summary>Represents a Shopify client details.</summary>
public class ClientDetails
{
    /// <summary>
    /// Shopify does not offer documentation for this field.
    /// </summary>
    [JsonProperty("accept_language")]
    public string? AcceptLanguage { get; set; }

    /// <summary>
    /// The browser screen height in pixels, if available.
    /// </summary>
    [JsonProperty("browser_height")]
    public int? BrowserHeight { get; set; }

    /// <summary>
    /// The browser IP address.
    /// </summary>
    [JsonProperty("browser_ip")]
    public string? BrowserIp { get; set; }

    /// <summary>
    /// The browser screen width in pixels, if available.
    /// </summary>
    [JsonProperty("browser_width")]
    public int? BrowserWidth { get; set; }

    /// <summary>
    /// A hash of the session.
    /// </summary>
    [JsonProperty("session_hash")]
    public string? SessionHash { get; set; }

    /// <summary>
    /// The browser's user agent string.
    /// </summary>
    [JsonProperty("user_agent")]
    public string? UserAgent { get; set; }
}