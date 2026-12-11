// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Deliverability.Dns
{
    /// <summary>
    /// The default resolver: a minimal RFC 1035 client over <see cref="System.Net.Sockets"/> that asks the operating
    /// system's configured nameservers. UDP is tried first with an EDNS0 buffer, and a truncated answer is retried over
    /// TCP. There is no DNS-over-HTTPS, no hard-coded public resolver and no third-party service.
    /// </summary>
    public sealed class SystemDnsResolver : IDnsResolver
    {
        private const int DnsPort = 53;
        private const int MaxUdpPayload = 4096;
        private const ushort TypeA = 1;
        private const ushort TypeCname = 5;
        private const ushort TypePtr = 12;
        private const ushort TypeMx = 15;
        private const ushort TypeTxt = 16;
        private const ushort TypeAaaa = 28;
        private const ushort ClassIn = 1;
        private const ushort TypeOpt = 41;
        private static readonly object ServerLock = new object();
        private static int _messageId;
        private static List<IPAddress>? _servers;

        private readonly int _timeoutMilliseconds;

        /// <summary>Creates the resolver.</summary>
        /// <param name="timeoutMilliseconds">How long one attempt may take, in milliseconds.</param>
        /// <exception cref="ArgumentOutOfRangeException">The timeout is not positive.</exception>
        public SystemDnsResolver(int timeoutMilliseconds)
        {
            if (timeoutMilliseconds <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(timeoutMilliseconds), "The timeout must be positive.");
            }
            _timeoutMilliseconds = timeoutMilliseconds;
        }

        /// <summary>Reads the TXT records at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer. Ordinary DNS outcomes are statuses, never exceptions.</returns>
        /// <exception cref="ArgumentException"><paramref name="name"/> is null or empty.</exception>
        /// <exception cref="InvalidOperationException">The operating system has no nameserver configured.</exception>
        public Task<DnsResult> QueryTxtAsync(string name, CancellationToken ct = default)
        {
            return QueryAsync(name, TypeTxt, ct);
        }

        /// <summary>Reads the A records at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer. Ordinary DNS outcomes are statuses, never exceptions.</returns>
        public Task<DnsResult> QueryAAsync(string name, CancellationToken ct = default)
        {
            return QueryAsync(name, TypeA, ct);
        }

        /// <summary>Reads the AAAA records at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer. Ordinary DNS outcomes are statuses, never exceptions.</returns>
        public Task<DnsResult> QueryAaaaAsync(string name, CancellationToken ct = default)
        {
            return QueryAsync(name, TypeAaaa, ct);
        }

        /// <summary>Reads the MX records at a name, lowest preference first.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer. Ordinary DNS outcomes are statuses, never exceptions.</returns>
        public Task<DnsResult> QueryMxAsync(string name, CancellationToken ct = default)
        {
            return QueryAsync(name, TypeMx, ct);
        }

        /// <summary>Reads the PTR records for an address, reversing it into <c>in-addr.arpa</c> or <c>ip6.arpa</c>.</summary>
        /// <param name="ipAddress">The address to reverse.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer. Ordinary DNS outcomes are statuses, never exceptions.</returns>
        /// <exception cref="ArgumentException">The address is not an IP address.</exception>
        public Task<DnsResult> QueryPtrAsync(string ipAddress, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(ipAddress))
            {
                throw new ArgumentException("An IP address is required.", nameof(ipAddress));
            }

            IPAddress? address;
            if (!IPAddress.TryParse(ipAddress.Trim(), out address) || address == null)
            {
                throw new ArgumentException("The address is not an IP address.", nameof(ipAddress));
            }

            return QueryAsync(ReverseName(address), TypePtr, ct);
        }

        /// <summary>Reads the CNAME record at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer. Ordinary DNS outcomes are statuses, never exceptions.</returns>
        public Task<DnsResult> QueryCnameAsync(string name, CancellationToken ct = default)
        {
            return QueryAsync(name, TypeCname, ct);
        }

        /// <summary>Sends one question to the first nameserver that answers.</summary>
        /// <param name="name">The name to read.</param>
        /// <param name="type">The record type.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer.</returns>
        private async Task<DnsResult> QueryAsync(string name, ushort type, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A DNS name is required.", nameof(name));
            }

            List<IPAddress> servers = NameServers();
            byte[] query = BuildQuery(NormalizeName(name), type);
            bool timedOut = false;
            Exception? lastFailure = null;

            for (int attempt = 0; attempt < servers.Count; attempt++)
            {
                UdpAttempt udp = await TryUdpAsync(servers[attempt], query, name, type, ct);
                if (udp.Failure != null)
                {
                    if (udp.Failure is OperationCanceledException)
                    {
                        timedOut = true;
                    }
                    else
                    {
                        lastFailure = udp.Failure;
                    }
                    continue;
                }
                if (udp.Answer == null)
                {
                    timedOut = true;
                    continue;
                }

                byte[] answer = udp.Answer;
                if (DnsMessage.IsTruncated(answer))
                {
                    TcpAttempt tcp = await TryTcpAsync(servers[attempt], query, name, type, ct);
                    if (tcp.Failure != null || tcp.Answer == null)
                    {
                        if (tcp.Failure != null && !(tcp.Failure is OperationCanceledException))
                        {
                            lastFailure = tcp.Failure;
                        }
                        timedOut = true;
                        continue;
                    }
                    answer = tcp.Answer;
                }

                DnsResult parsed = DnsMessage.Parse(answer, type);
                if (parsed.Status != DnsStatus.ServerFail)
                {
                    return parsed;
                }
            }

            if (ct.IsCancellationRequested)
            {
                throw new OperationCanceledException(ct);
            }
            if (lastFailure == null && timedOut)
            {
                return new DnsResult(DnsStatus.Timeout, Array.Empty<string>());
            }
            return new DnsResult(DnsStatus.ServerFail, Array.Empty<string>());
        }

        /// <summary>Runs one UDP query with a timeout, reporting ordinary network failures as values.</summary>
        /// <param name="server">The nameserver.</param>
        /// <param name="query">The query packet.</param>
        /// <param name="name">The name queried, for the log.</param>
        /// <param name="type">The record type queried, for the log.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer, or the failure with no answer.</returns>
        private async Task<UdpAttempt> TryUdpAsync(IPAddress server, byte[] query, string name, ushort type, CancellationToken ct)
        {
            using UdpClient client = new UdpClient(server.AddressFamily);
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(_timeoutMilliseconds);

            try
            {
                await client.SendAsync(query.AsMemory(), new IPEndPoint(server, DnsPort), timeout.Token);
                UdpReceiveResult answer = await client.ReceiveAsync(timeout.Token);
                return new UdpAttempt(answer.Buffer, null);
            }
            catch (Exception error)
            {
                DnsLog.Warning(name, type, server, error);
                return new UdpAttempt(null, error);
            }
        }

        /// <summary>Runs one TCP query, used when a UDP answer is truncated.</summary>
        /// <param name="server">The nameserver.</param>
        /// <param name="query">The query packet.</param>
        /// <param name="name">The name queried, for the log.</param>
        /// <param name="type">The record type queried, for the log.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer, or the failure with no answer.</returns>
        private async Task<TcpAttempt> TryTcpAsync(IPAddress server, byte[] query, string name, ushort type, CancellationToken ct)
        {
            using TcpClient client = new TcpClient(server.AddressFamily);
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(_timeoutMilliseconds);

            try
            {
                await client.ConnectAsync(server, DnsPort, timeout.Token);

                NetworkStream stream = client.GetStream();
                byte[] framed = new byte[query.Length + 2];
                framed[0] = (byte)(query.Length >> 8);
                framed[1] = (byte)(query.Length & 0xFF);
                query.CopyTo(framed, 2);
                await stream.WriteAsync(framed, timeout.Token);
                await stream.FlushAsync(timeout.Token);

                byte[] header = new byte[2];
                await ReadExactlyAsync(stream, header, timeout.Token);
                int length = (header[0] << 8) | header[1];
                if (length <= 0 || length > 65535)
                {
                    return new TcpAttempt(null, new IOException("The DNS server sent an invalid answer length."));
                }

                byte[] answer = new byte[length];
                await ReadExactlyAsync(stream, answer, timeout.Token);
                return new TcpAttempt(answer, null);
            }
            catch (Exception error)
            {
                DnsLog.Warning(name, type, server, error);
                return new TcpAttempt(null, error);
            }
        }

        /// <summary>Reads a fixed number of bytes from a stream.</summary>
        /// <param name="stream">The stream.</param>
        /// <param name="buffer">The buffer to fill.</param>
        /// <param name="ct">Cancels the read.</param>
        private static async Task ReadExactlyAsync(NetworkStream stream, byte[] buffer, CancellationToken ct)
        {
            int read = 0;
            while (read < buffer.Length)
            {
                int count = await stream.ReadAsync(buffer.AsMemory(read, buffer.Length - read), ct);
                if (count == 0)
                {
                    throw new IOException("The DNS server closed the connection early.");
                }
                read += count;
            }
        }

        /// <summary>Builds a standard recursive query with an EDNS0 OPT record for a 4096-byte answer.</summary>
        /// <param name="name">The normalized name.</param>
        /// <param name="type">The record type.</param>
        /// <returns>The query packet.</returns>
        private static byte[] BuildQuery(string name, ushort type)
        {
            ushort id = (ushort)(Interlocked.Increment(ref _messageId) & 0xFFFF);
            List<byte> packet = new List<byte>(64);
            packet.Add((byte)(id >> 8));
            packet.Add((byte)(id & 0xFF));
            packet.Add(0x01);
            packet.Add(0x00); // Recursion desired.
            packet.Add(0x00);
            packet.Add(0x01); // One question.
            packet.Add(0x00);
            packet.Add(0x00); // No answer records.
            packet.Add(0x00);
            packet.Add(0x00); // No authority records.
            packet.Add(0x00);
            packet.Add(0x01); // One additional record: the OPT record.

            string[] labels = name.Split('.');
            for (int i = 0; i < labels.Length; i++)
            {
                byte[] label = Encoding.ASCII.GetBytes(labels[i]);
                packet.Add((byte)label.Length);
                packet.AddRange(label);
            }
            packet.Add(0x00);

            packet.Add((byte)(type >> 8));
            packet.Add((byte)(type & 0xFF));
            packet.Add((byte)(ClassIn >> 8));
            packet.Add((byte)(ClassIn & 0xFF));

            packet.Add(0x00); // OPT record: root name.
            packet.Add((byte)(TypeOpt >> 8));
            packet.Add((byte)(TypeOpt & 0xFF));
            packet.Add((byte)(MaxUdpPayload >> 8));
            packet.Add((byte)(MaxUdpPayload & 0xFF));
            packet.Add(0x00);
            packet.Add(0x00);
            packet.Add(0x00);
            packet.Add(0x00);
            packet.Add(0x00);
            packet.Add(0x00);

            return packet.ToArray();
        }

        /// <summary>Normalizes a name: trimmed, no trailing dot, lower case.</summary>
        /// <param name="name">The name to normalize.</param>
        /// <returns>The normalized name.</returns>
        private static string NormalizeName(string name)
        {
            string trimmed = name.Trim();
            if (trimmed.EndsWith(".", StringComparison.Ordinal))
            {
                trimmed = trimmed.Substring(0, trimmed.Length - 1);
            }
            return trimmed.ToLowerInvariant();
        }

        /// <summary>Reverses an address into the <c>arpa</c> name PTR records live under.</summary>
        /// <param name="address">The address.</param>
        /// <returns>The reverse name.</returns>
        private static string ReverseName(IPAddress address)
        {
            byte[] bytes = address.GetAddressBytes();
            if (bytes.Length == 4)
            {
                return bytes[3].ToString(CultureInfo.InvariantCulture) + "."
                    + bytes[2].ToString(CultureInfo.InvariantCulture) + "."
                    + bytes[1].ToString(CultureInfo.InvariantCulture) + "."
                    + bytes[0].ToString(CultureInfo.InvariantCulture) + ".in-addr.arpa";
            }

            StringBuilder builder = new StringBuilder();
            for (int i = bytes.Length - 1; i >= 0; i--)
            {
                builder.Append((bytes[i] & 0x0F).ToString("x", CultureInfo.InvariantCulture)).Append('.');
                builder.Append((bytes[i] >> 4).ToString("x", CultureInfo.InvariantCulture)).Append('.');
            }
            builder.Append("ip6.arpa");
            return builder.ToString();
        }

        /// <summary>The configured nameservers, discovered once from the network interfaces and the resolver file.</summary>
        /// <returns>At least one address, IPv4 first.</returns>
        /// <exception cref="InvalidOperationException">The operating system has no nameserver configured.</exception>
        private static List<IPAddress> NameServers()
        {
            lock (ServerLock)
            {
                if (_servers != null)
                {
                    return _servers;
                }

                List<IPAddress> found = new List<IPAddress>();
                NetworkInterface[] interfaces = NetworkInterface.GetAllNetworkInterfaces();
                for (int i = 0; i < interfaces.Length; i++)
                {
                    if (interfaces[i].OperationalStatus != OperationalStatus.Up)
                    {
                        continue;
                    }
                    foreach (IPAddress address in interfaces[i].GetIPProperties().DnsAddresses)
                    {
                        if (!found.Contains(address))
                        {
                            found.Add(address);
                        }
                    }
                }

                if (found.Count == 0)
                {
                    found.AddRange(ReadResolvConf());
                }
                if (found.Count == 0)
                {
                    throw new InvalidOperationException("The operating system has no DNS nameserver configured.");
                }

                found.Sort(CompareAddressFamily);
                _servers = found;
                return _servers;
            }
        }

        /// <summary>Reads nameservers from <c>/etc/resolv.conf</c>, used where the interfaces do not list them.</summary>
        /// <returns>The addresses found, or an empty list.</returns>
        private static List<IPAddress> ReadResolvConf()
        {
            List<IPAddress> found = new List<IPAddress>();
            if (!File.Exists("/etc/resolv.conf"))
            {
                return found;
            }

            string[] lines = File.ReadAllLines("/etc/resolv.conf");
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (!line.StartsWith("nameserver", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                string[] parts = line.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2)
                {
                    continue;
                }
                IPAddress? address;
                if (IPAddress.TryParse(parts[1], out address) && address != null && !found.Contains(address))
                {
                    found.Add(address);
                }
            }
            return found;
        }

        /// <summary>One UDP attempt: the answer, or the failure with no answer.</summary>
        private readonly struct UdpAttempt
        {
            internal UdpAttempt(byte[]? answer, Exception? failure)
            {
                Answer = answer;
                Failure = failure;
            }

            internal byte[]? Answer { get; }

            internal Exception? Failure { get; }
        }

        /// <summary>One TCP attempt: the answer, or the failure with no answer.</summary>
        private readonly struct TcpAttempt
        {
            internal TcpAttempt(byte[]? answer, Exception? failure)
            {
                Answer = answer;
                Failure = failure;
            }

            internal byte[]? Answer { get; }

            internal Exception? Failure { get; }
        }

        /// <summary>Puts IPv4 nameservers before IPv6 ones.</summary>
        /// <param name="left">The first address.</param>
        /// <param name="right">The second address.</param>
        /// <returns>The comparison result.</returns>
        private static int CompareAddressFamily(IPAddress left, IPAddress right)
        {
            bool leftV4 = left.AddressFamily == AddressFamily.InterNetwork;
            bool rightV4 = right.AddressFamily == AddressFamily.InterNetwork;
            if (leftV4 == rightV4)
            {
                return string.CompareOrdinal(left.ToString(), right.ToString());
            }
            return leftV4 ? -1 : 1;
        }
    }
}
