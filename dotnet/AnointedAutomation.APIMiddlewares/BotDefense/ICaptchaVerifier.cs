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

    /// <summary>Verifies captcha tokens server side.</summary>
    public interface ICaptchaVerifier
    {
        /// <summary>
        /// Verifies a token. Never throws for provider or network failures: those return a failed result (fail closed).
        /// </summary>
        /// <param name="token">The token the browser sent.</param>
        /// <param name="remoteIp">The client IP, or null.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>The verdict.</returns>
        Task<CaptchaResult> VerifyAsync(string? token, string? remoteIp, CancellationToken cancellationToken);
    }
}
