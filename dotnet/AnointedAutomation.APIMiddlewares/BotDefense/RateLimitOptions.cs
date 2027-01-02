// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using AnointedAutomation.APIMiddleware.Security;
using AnointedAutomation.WebCrawling;

namespace AnointedAutomation.APIMiddleware.BotDefense
{

    /// <summary>Rate limiting.</summary>
    public class RateLimitOptions
    {
        /// <summary>Gets or sets whether rate limiting is active. Off by default.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public bool Enabled { get; set; }

        /// <summary>Gets or sets requests per IP per window across all paths (0 disables the global limit).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int PerIpLimit { get; set; }

        /// <summary>Gets or sets the global window length.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public TimeSpan PerIpWindow { get; set; } = TimeSpan.FromMinutes(1);

        /// <summary>Gets or sets per-route limits; the longest matching prefix applies.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public List<RouteRateLimit> Routes { get; set; } = new List<RouteRateLimit>();
    }
}
