// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

using static AnointedAutomation.Deliverability.Dns.DnsLimits;

namespace AnointedAutomation.Deliverability.Dns
{

    /// <summary>
    /// The result of one transport call: the response bytes, or the failure that stopped it. Carrying the exception
    /// back to the resolver keeps it out of a silent catch and out of a log the library does not have.
    /// </summary>
    internal sealed class DnsSendOutcome
    {
        /// <summary>Creates an outcome.</summary>
        /// <param name="response">The response bytes, or null when no answer arrived in time.</param>
        /// <param name="error">The failure, or null when the call returned.</param>
        internal DnsSendOutcome(byte[]? response, Exception? error)
        {
            Response = response;
            Error = error;
        }

        /// <summary>The socket or stream failure, or null when the call returned.</summary>
        internal Exception? Error { get; }

        /// <summary>The response bytes, or null when no answer arrived in time or the call failed.</summary>
        internal byte[]? Response { get; }
    }
}
