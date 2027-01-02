// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using AnointedAutomation.APIMiddleware.Security;
using AnointedAutomation.WebCrawling;

namespace AnointedAutomation.APIMiddleware.BotDefense
{

    /// <summary>One path-specific rate limit.</summary>
    public class RouteRateLimit
    {
        /// <summary>Gets or sets the requests allowed per window per IP.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int Limit { get; set; }

        /// <summary>Gets or sets the path prefix.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public required string PathPrefix { get; set; }

        /// <summary>Gets or sets the window length.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public TimeSpan Window { get; set; } = TimeSpan.FromMinutes(1);
    }
}
