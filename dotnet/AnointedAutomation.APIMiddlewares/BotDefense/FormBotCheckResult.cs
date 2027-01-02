// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using AnointedAutomation.APIMiddleware.Security;
using AnointedAutomation.APIMiddleware.Utility;
using AnointedAutomation.Logging;
using Microsoft.AspNetCore.Http;

namespace AnointedAutomation.APIMiddleware.BotDefense
{
    /// <summary>The outcome of a form bot check.</summary>
    public enum FormBotCheckResult
    {
        /// <summary>No bot signal (or the guard is off).</summary>
        Ok = 0,

        /// <summary>The hidden honeypot field was filled in.</summary>
        HoneypotFilled = 1,

        /// <summary>The form was submitted faster than a human could.</summary>
        TooFast = 2,

        /// <summary>The timing token is missing, forged or expired.</summary>
        InvalidTiming = 3
    }
}
