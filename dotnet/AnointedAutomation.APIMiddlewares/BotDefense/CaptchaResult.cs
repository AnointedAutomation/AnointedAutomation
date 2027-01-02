// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.APIMiddleware.BotDefense
{

    /// <summary>The verdict on one captcha token.</summary>
    public sealed class CaptchaResult
    {
        /// <summary>Gets or sets a short reason when the token did not pass.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? Reason { get; set; }

        /// <summary>Gets or sets the provider's score, when it gave one.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public double? Score { get; set; }

        /// <summary>Gets or sets whether the token passed (valid and, when a score exists, at or above the threshold).</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public bool Success { get; set; }
    }
}
