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

    /// <summary>
    /// The real transport: UDP on port 53 with a 4096 byte buffer (RFC 6891 section 6), and TCP with the two byte
    /// length prefix for a truncated answer (RFC 1035 section 4.2.2).
    /// </summary>
    internal sealed class DnsSystemTransport : IDnsTransport
    {
        private const int DnsPort = 53;

        /// <summary>Sends the query over TCP with its two byte length prefix.</summary>
        /// <param name="server">The server to ask.</param>
        /// <param name="query">The query bytes.</param>
        /// <param name="timeout">How long to wait for an answer.</param>
        /// <param name="ct">Cancels the wait.</param>
        /// <returns>The response bytes, or null when no answer arrived in time.</returns>
        public async Task<byte[]?> SendTcpAsync(IPAddress server, byte[] query, TimeSpan timeout, CancellationToken ct)
        {
            using (TcpClient client = new TcpClient(server.AddressFamily))
            {
                Task connect = client.ConnectAsync(server, DnsPort);
                Task connected = await Task.WhenAny(connect, Task.Delay(timeout, ct)).ConfigureAwait(false);
                if (connected != connect)
                {
                    return null;
                }

                await connect.ConfigureAwait(false);
                using (NetworkStream stream = client.GetStream())
                {
                    byte[] framed = new byte[query.Length + 2];
                    framed[0] = (byte)(query.Length >> 8);
                    framed[1] = (byte)(query.Length & 0xFF);
                    Array.Copy(query, 0, framed, 2, query.Length);
                    await stream.WriteAsync(framed, 0, framed.Length, ct).ConfigureAwait(false);

                    byte[]? response = await ReadExactlyAsync(stream, 2, timeout, ct).ConfigureAwait(false);
                    if (response == null)
                    {
                        return null;
                    }

                    int length = (response[0] << 8) | response[1];
                    if (length > MaxTcpResponseSize)
                    {
                        throw new InvalidDataException("A TCP DNS response is longer than 65535 bytes.");
                    }

                    return await ReadExactlyAsync(stream, length, timeout, ct).ConfigureAwait(false);
                }
            }
        }

        /// <summary>Sends the query over UDP.</summary>
        /// <param name="server">The server to ask.</param>
        /// <param name="query">The query bytes.</param>
        /// <param name="timeout">How long to wait for an answer.</param>
        /// <param name="ct">Cancels the wait.</param>
        /// <returns>The response bytes, or null when no answer arrived in time.</returns>
        public async Task<byte[]?> SendUdpAsync(IPAddress server, byte[] query, TimeSpan timeout, CancellationToken ct)
        {
            using (UdpClient client = new UdpClient(server.AddressFamily))
            {
                await client.SendAsync(query, query.Length, new IPEndPoint(server, DnsPort)).ConfigureAwait(false);
                // Cancellation wins through the delay and returns null. Cancelling the receive
                // as well could instead surface a cancelled task when both complete together.
                Task<UdpReceiveResult> receive = client.ReceiveAsync(CancellationToken.None).AsTask();
                Task finished = await Task.WhenAny(receive, Task.Delay(timeout, ct)).ConfigureAwait(false);
                if (finished != receive)
                {
                    return null;
                }

                return receive.Result.Buffer;
            }
        }

        /// <summary>Reads exactly one buffer from the stream, or null when the wait ran out.</summary>
        private static async Task<byte[]?> ReadExactlyAsync(NetworkStream stream, int length, TimeSpan timeout, CancellationToken ct)
        {
            byte[] buffer = new byte[length];
            int read = 0;
            while (read < length)
            {
                Task<int> pending = stream.ReadAsync(buffer, read, length - read, ct);
                Task finished = await Task.WhenAny(pending, Task.Delay(timeout, ct)).ConfigureAwait(false);
                if (finished != pending)
                {
                    return null;
                }

                int count = pending.Result;
                if (count == 0)
                {
                    return null;
                }

                read += count;
            }

            return buffer;
        }
    }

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
