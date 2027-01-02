// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace AnointedAutomation.APIMiddleware.BotDefense.WebBotAuth
{
    /// <summary>
    /// Outcome of verifying a Web Bot Auth signed request. <see cref="None"/> is the undetermined value (the enum
    /// convention for value 0) and is never returned.
    /// </summary>
    public enum WebBotAuthStatus
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>The signature verified against the agent's published key directory.</summary>
        Verified = 1,

        /// <summary>The request carried no Signature-Input or Signature header.</summary>
        Unsigned = 2,

        /// <summary>The signature was present but did not verify, or did not cover the required components.</summary>
        InvalidSignature = 3,

        /// <summary>The signature used an algorithm this build cannot verify (Ed25519 without a host verifier).</summary>
        UnsupportedAlgorithm = 4,

        /// <summary>The agent's key directory could not be fetched or parsed.</summary>
        DirectoryUnavailable = 5,

        /// <summary>The signature headers were present but could not be parsed.</summary>
        Malformed = 6
    }
}
