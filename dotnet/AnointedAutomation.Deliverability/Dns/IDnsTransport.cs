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
    /// Sends one DNS query to one server and returns the response bytes, so the resolver is testable with captured
    /// bytes and no socket. A null result means the server did not answer in time.
    /// </summary>
    internal interface IDnsTransport
    {

        /// <summary>Sends the query over TCP and waits at most <paramref name="timeout"/>.</summary>
        /// <param name="server">The server to ask, on port 53.</param>
        /// <param name="query">The query bytes.</param>
        /// <param name="timeout">How long to wait for an answer.</param>
        /// <param name="ct">Cancels the wait.</param>
        /// <returns>The response bytes, or null when no answer arrived in time.</returns>
        Task<byte[]?> SendTcpAsync(IPAddress server, byte[] query, TimeSpan timeout, CancellationToken ct);
        /// <summary>Sends the query over UDP and waits at most <paramref name="timeout"/>.</summary>
        /// <param name="server">The server to ask, on port 53.</param>
        /// <param name="query">The query bytes.</param>
        /// <param name="timeout">How long to wait for an answer.</param>
        /// <param name="ct">Cancels the wait.</param>
        /// <returns>The response bytes, or null when no answer arrived in time.</returns>
        Task<byte[]?> SendUdpAsync(IPAddress server, byte[] query, TimeSpan timeout, CancellationToken ct);
    }
}
