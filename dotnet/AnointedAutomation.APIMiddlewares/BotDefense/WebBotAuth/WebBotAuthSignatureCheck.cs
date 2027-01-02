// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Security.Cryptography;
using AnointedAutomation.Logging;

namespace AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth
{
    /// <summary>
    /// What a signature verifier decided. <see cref="None"/> is the undetermined value (the enum convention for
    /// value 0) and is never returned.
    /// </summary>
    public enum WebBotAuthSignatureCheck
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>The signature is valid for this key and base.</summary>
        Valid = 1,

        /// <summary>The signature is not valid.</summary>
        Invalid = 2,

        /// <summary>This verifier does not implement the algorithm.</summary>
        Unsupported = 3
    }
}
