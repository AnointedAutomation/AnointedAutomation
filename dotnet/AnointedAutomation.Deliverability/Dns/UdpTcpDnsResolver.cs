// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

using static AnointedAutomation.Deliverability.Dns.DnsLimits;

namespace AnointedAutomation.Deliverability.Dns
{
    /// <summary>
    /// The default <see cref="IDnsResolver"/>: a dependency-free RFC 1035 client that asks the given name servers over
    /// UDP with an EDNS0 record, repeats the query over TCP when the answer was truncated, retries a bounded number of
    /// times, caps the response size, and caches one answer per name and type for its own lifetime so a check never
    /// asks twice. Ordinary DNS outcomes are statuses, never exceptions.
    /// </summary>
    public sealed class UdpTcpDnsResolver : IDnsResolver
    {
        private const int MaxUdpResponseSize = 4096;

        private static int _instanceCount;
        private readonly ConcurrentDictionary<string, Lazy<Task<DnsResult>>> _cache;
        private readonly System.Threading.Lock _errorLock = new System.Threading.Lock();
        private readonly SemaphoreSlim _gate;
        private readonly Func<ushort> _idSource;
        private readonly List<string> _lastErrors = new List<string>();
        private readonly DnsResolverOptions _options;
        private readonly IDnsTransport _transport;

        /// <summary>Creates the resolver with the real transport and a random query id.</summary>
        /// <param name="options">The name servers, timeout, retries and concurrency. Not null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
        public UdpTcpDnsResolver(DnsResolverOptions options)
            : this(options, new DnsSystemTransport(), NextId)
        {
        }

        /// <summary>Creates the resolver with the transport and query id source a test supplies.</summary>
        /// <param name="options">The name servers, timeout, retries and concurrency.</param>
        /// <param name="transport">Sends the queries.</param>
        /// <param name="idSource">Produces the 16 bit query id.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        internal UdpTcpDnsResolver(DnsResolverOptions options, IDnsTransport transport, Func<ushort> idSource)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            if (transport == null)
            {
                throw new ArgumentNullException(nameof(transport));
            }
            if (idSource == null)
            {
                throw new ArgumentNullException(nameof(idSource));
            }

            Interlocked.Increment(ref _instanceCount);
            _options = options;
            _transport = transport;
            _idSource = idSource;
            _gate = new SemaphoreSlim(options.MaxConcurrency, options.MaxConcurrency);
            _cache = new ConcurrentDictionary<string, Lazy<Task<DnsResult>>>(StringComparer.Ordinal);
        }

        /// <summary>
        /// The transport failures this resolver caught, as <c>&lt;type&gt; &lt;name&gt;: &lt;ExceptionType&gt;:
        /// &lt;Message&gt;</c>, so the caller can report what happened without the library depending on a logger.
        /// </summary>
        public IReadOnlyList<string> LastErrors
        {
            get
            {
                lock (_errorLock)
                {
                    return new List<string>(_lastErrors).AsReadOnly();
                }
            }
        }

        /// <summary>
        /// How many resolvers this process has constructed. The parity fixture tests (#846) read it before and after
        /// their run to prove no fixture built a real resolver, so every DNS read there goes through
        /// <c>FakeDnsResolver</c>.
        /// </summary>
        internal static int InstanceCount
        {
            get { return Volatile.Read(ref _instanceCount); }
        }

        /// <summary>Reads the AAAA records at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>One record per IPv6 address.</returns>
        /// <exception cref="ArgumentException">The name is empty.</exception>
        public Task<DnsResult> QueryAaaaAsync(string name, CancellationToken ct = default)
        {
            return QueryAsync(name, DnsMessage.TypeAaaa, ct);
        }

        /// <summary>Reads the A records at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>One record per IPv4 address.</returns>
        /// <exception cref="ArgumentException">The name is empty.</exception>
        public Task<DnsResult> QueryAAsync(string name, CancellationToken ct = default)
        {
            return QueryAsync(name, DnsMessage.TypeA, ct);
        }

        /// <summary>Reads the CNAME record at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The target name when the name is an alias.</returns>
        /// <exception cref="ArgumentException">The name is empty.</exception>
        public Task<DnsResult> QueryCnameAsync(string name, CancellationToken ct = default)
        {
            return QueryAsync(name, DnsMessage.TypeCname, ct);
        }

        /// <summary>Reads the MX records at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>One record per MX record as <c>"&lt;preference&gt; &lt;host&gt;"</c>, lowest preference first.</returns>
        /// <exception cref="ArgumentException">The name is empty.</exception>
        public Task<DnsResult> QueryMxAsync(string name, CancellationToken ct = default)
        {
            return QueryAsync(name, DnsMessage.TypeMx, ct);
        }

        /// <summary>Reads the PTR records for an address.</summary>
        /// <param name="ipAddress">The address to reverse.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>One record per PTR name.</returns>
        /// <exception cref="ArgumentException">The value is not an IP address.</exception>
        public Task<DnsResult> QueryPtrAsync(string ipAddress, CancellationToken ct = default)
        {
            IPAddress? address;
            if (!IPAddress.TryParse(ipAddress, out address))
            {
                throw new ArgumentException("QueryPtrAsync needs an IP address.", nameof(ipAddress));
            }

            return QueryAsync(ReverseName(address), DnsMessage.TypePtr, ct);
        }

        /// <summary>Reads the TXT records at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>One record per TXT record, its character-strings joined.</returns>
        /// <exception cref="ArgumentException">The name is empty.</exception>
        public Task<DnsResult> QueryTxtAsync(string name, CancellationToken ct = default)
        {
            return QueryAsync(name, DnsMessage.TypeTxt, ct);
        }

        /// <summary>The reverse lookup name of an address: reversed octets or nibbles under the ARPA domain.</summary>
        /// <param name="address">The address to reverse.</param>
        /// <returns>The name to ask for a PTR record.</returns>
        internal static string ReverseName(IPAddress address)
        {
            byte[] bytes = address.GetAddressBytes();
            if (bytes.Length == 4)
            {
                return bytes[3].ToString(CultureInfo.InvariantCulture) + "." + bytes[2].ToString(CultureInfo.InvariantCulture)
                    + "." + bytes[1].ToString(CultureInfo.InvariantCulture) + "." + bytes[0].ToString(CultureInfo.InvariantCulture) + ".in-addr.arpa";
            }

            System.Text.StringBuilder builder = new System.Text.StringBuilder(72);
            for (int i = bytes.Length - 1; i >= 0; i--)
            {
                builder.Append((bytes[i] & 0x0F).ToString("x", CultureInfo.InvariantCulture));
                builder.Append('.');
                builder.Append((bytes[i] >> 4).ToString("x", CultureInfo.InvariantCulture));
                builder.Append('.');
            }

            builder.Append("ip6.arpa");
            return builder.ToString();
        }

        private static int CompareMx(string left, string right)
        {
            int byPreference = Preference(left).CompareTo(Preference(right));
            if (byPreference != 0)
            {
                return byPreference;
            }

            return string.CompareOrdinal(left, right);
        }

        /// <summary>
        /// Asks every name server, retrying the query, and maps the outcome to a status. The query is bounded by its
        /// own timeout and belongs to the resolver, not to one caller, so it is never canceled by a caller's token.
        /// </summary>
        private async Task<DnsResult> ExecuteAsync(string name, ushort qtype)
        {
            await _gate.WaitAsync(CancellationToken.None).ConfigureAwait(false);
            try
            {
                ushort id = _idSource();
                byte[] query = DnsMessage.BuildQuery(id, name, qtype, true);
                bool anyTransportError = false;

                for (int attempt = 0; attempt <= _options.Retries; attempt++)
                {
                    for (int s = 0; s < _options.Nameservers.Count; s++)
                    {
                        IPAddress server = _options.Nameservers[s];
                        (DnsResult? answer, bool transportError) = await QueryServerAsync(
                            server, query, (id, name, qtype)).ConfigureAwait(false);
                        if (answer != null)
                        {
                            return answer;
                        }

                        anyTransportError |= transportError;
                    }
                }

                // No answer at all is a timeout; a transport failure along the way is the server's fault.
                DnsStatus status = anyTransportError ? DnsStatus.ServerFail : DnsStatus.Timeout;
                return new DnsResult(status, Array.Empty<string>());
            }
            finally
            {
                _gate.Release();
            }
        }

        private static ushort NextId()
        {
            return (ushort)RandomNumberGenerator.GetInt32(0, 65536);
        }

        /// <summary>Records why a response could not be read and reports the server as failed.</summary>
        /// <param name="server">The server that answered.</param>
        /// <param name="name">The name that was asked about.</param>
        /// <param name="error">The parse failure.</param>
        /// <returns>A <see cref="DnsStatus.ServerFail"/> answer.</returns>
        private DnsResult ParseFailure(IPAddress server, string name, DnsParseException error)
        {
            RecordError(server, name, error);
            return new DnsResult(DnsStatus.ServerFail, Array.Empty<string>());
        }

        private static int Preference(string record)
        {
            int space = record.IndexOf(' ');
            if (space < 0)
            {
                return int.MaxValue;
            }

            int preference;
            if (!int.TryParse(record.Substring(0, space), NumberStyles.Integer, CultureInfo.InvariantCulture, out preference))
            {
                return int.MaxValue;
            }

            return preference;
        }

        /// <summary>
        /// Answers one query from the per-run cache, or asks the name servers. The cached task is created once and runs
        /// on the resolver's own lifetime, so two concurrent callers share one network query while each caller's token
        /// cancels only its own wait; a caller that gives up never leaves a canceled answer behind for the next one.
        /// </summary>
        private Task<DnsResult> QueryAsync(string name, ushort qtype, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A DNS query needs a name.", nameof(name));
            }

            string normalized = name.Trim();
            if (normalized.EndsWith(".", StringComparison.Ordinal))
            {
                normalized = normalized.Substring(0, normalized.Length - 1);
            }

            string key = qtype.ToString(CultureInfo.InvariantCulture) + "|" + normalized.ToLowerInvariant();
            Lazy<Task<DnsResult>> entry = _cache.GetOrAdd(
                key,
                _ => new Lazy<Task<DnsResult>>(
                    () => ExecuteAsync(normalized, qtype),
                    LazyThreadSafetyMode.ExecutionAndPublication));

            // The shared query ignores the caller's token on purpose; the wait below is what the token cancels.
            return entry.Value.WaitAsync(ct);
        }

        private async Task<(DnsResult? Answer, bool TransportError)> QueryServerAsync(
            IPAddress server, byte[] query, (ushort Id, string Name, ushort Type) question)
        {
            DnsSendOutcome sent = await SendAsync(false, server, query, CancellationToken.None).ConfigureAwait(false);
            if (sent.Error != null)
            {
                RecordError(server, question.Name, sent.Error);
                return (null, true);
            }

            byte[]? response = sent.Response;
            if (response == null)
            {
                return (null, false);
            }
            if (response.Length > MaxUdpResponseSize)
            {
                return (new DnsResult(DnsStatus.ServerFail, Array.Empty<string>()), false);
            }

            if (DnsMessage.IsTruncated(response))
            {
                // RFC 1035 section 4.2.1: a truncated answer is repeated over TCP.
                sent = await SendAsync(true, server, query, CancellationToken.None).ConfigureAwait(false);
                if (sent.Error != null)
                {
                    RecordError(server, question.Name, sent.Error);
                    return (null, true);
                }

                response = sent.Response;
                if (response == null)
                {
                    return (null, false);
                }
                if (response.Length > MaxTcpResponseSize)
                {
                    return (new DnsResult(DnsStatus.ServerFail, Array.Empty<string>()), false);
                }
            }

            return (ReadAnswer(server, response, question), false);
        }

        private DnsResult? ReadAnswer(IPAddress server, byte[] response, (ushort Id, string Name, ushort Type) question)
        {
            (ushort id, string name, ushort qtype) = question;
            DnsParsed parsed;
            try
            {
                if (!DnsMessage.Matches(response, id, name, qtype))
                {
                    // A late or foreign packet is discarded and the wait continues (RFC 5452 9.1).
                    return null;
                }

                parsed = DnsMessage.Parse(response, id, name, qtype);
            }
            catch (DnsParseException error)
            {
                LogMessage.Warning("The DNS answer from " + server + " for " + name + " could not be parsed; the server is reported as failed.", error);
                return ParseFailure(server, name, error);
            }

            if (parsed.Status == DnsStatus.Ok && qtype == DnsMessage.TypeMx)
            {
                return new DnsResult(DnsStatus.Ok, SortByPreference(parsed.Records));
            }

            return new DnsResult(parsed.Status, parsed.Records);
        }

        /// <summary>Records one transport failure for the caller, without the stack trace.</summary>
        private void RecordError(IPAddress server, string name, Exception error)
        {
            string line = server + " " + name + ": " + error.GetType().Name + ": " + error.Message;
            lock (_errorLock)
            {
                _lastErrors.Add(line);
            }
        }

        /// <summary>
        /// Sends one query over UDP or TCP and carries any transport failure back to the caller instead of swallowing
        /// it, so <see cref="LastErrors"/> names what stopped the call.
        /// </summary>
        /// <param name="tcp">True to send over TCP, false for UDP.</param>
        /// <param name="server">The server to ask.</param>
        /// <param name="query">The query bytes.</param>
        /// <param name="ct">Cancels the wait.</param>
        /// <returns>The response bytes or the failure.</returns>
        private async Task<DnsSendOutcome> SendAsync(bool tcp, IPAddress server, byte[] query, CancellationToken ct)
        {
            try
            {
                byte[]? response;
                if (tcp)
                {
                    response = await _transport.SendTcpAsync(server, query, _options.QueryTimeout, ct).ConfigureAwait(false);
                }
                else
                {
                    response = await _transport.SendUdpAsync(server, query, _options.QueryTimeout, ct).ConfigureAwait(false);
                }

                return new DnsSendOutcome(response, null);
            }
            catch (SocketException error)
            {
                LogMessage.Warning("The DNS query to " + server + " over " + TransportName(tcp) + " failed with a socket error.", error);
                return new DnsSendOutcome(null, error);
            }
            catch (IOException error)
            {
                LogMessage.Warning("The DNS query to " + server + " over " + TransportName(tcp) + " failed with an I/O error.", error);
                return new DnsSendOutcome(null, error);
            }
        }

        /// <summary>Orders MX records by preference, then host, so the same answer always reads the same way.</summary>
        private static List<string> SortByPreference(IReadOnlyList<string> records)
        {
            List<string> sorted = new List<string>(records);
            sorted.Sort(CompareMx);
            return sorted;
        }

        /// <summary>Names the transport for a log line.</summary>
        /// <param name="tcp">True for TCP, false for UDP.</param>
        /// <returns>TCP or UDP.</returns>
        private static string TransportName(bool tcp)
        {
            if (tcp)
            {
                return "TCP";
            }

            return "UDP";
        }
    }
}
