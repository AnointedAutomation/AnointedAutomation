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
    /// <summary>Supported captcha providers.</summary>
    public enum CaptchaProvider
    {
        /// <summary>Google reCAPTCHA v3 (score based).</summary>
        ReCaptchaV3 = 1,

        /// <summary>Cloudflare Turnstile.</summary>
        Turnstile = 2,

        /// <summary>hCaptcha.</summary>
        HCaptcha = 3
    }
}
