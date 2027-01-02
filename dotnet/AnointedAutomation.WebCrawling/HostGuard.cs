// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.WebCrawling
{
    /// <summary>
    /// The one outbound host guard shared by every package that fetches a URL chosen by someone else (the SEO audit,
    /// the Web Bot Auth key directory). It refuses loopback, private, link-local, documentation, multicast and other
    /// non-public addresses and names, and builds a handler whose connect callback resolves once, validates every
    /// answer and connects to the address it validated, so DNS rebinding cannot move a connection to a private
    /// target. Compiled into each package as a linked source file, so no package references another for it.
    /// </summary>
    public static class HostGuard
    {

        private const string AaDuplicateLiteral1 = " could not be resolved.";
        private const string HostPrefix = "The host ";

        private static readonly IPNetwork[] BlockedV4 =
        {
            IPNetwork.Parse("0.0.0.0/8"),
            IPNetwork.Parse("10.0.0.0/8"),
            IPNetwork.Parse("100.64.0.0/10"),
            IPNetwork.Parse("127.0.0.0/8"),
            IPNetwork.Parse("169.254.0.0/16"),
            IPNetwork.Parse("172.16.0.0/12"),
            IPNetwork.Parse("192.0.0.0/24"),
            IPNetwork.Parse("192.0.2.0/24"),
            IPNetwork.Parse("192.88.99.0/24"),
            IPNetwork.Parse("192.168.0.0/16"),
            IPNetwork.Parse("198.18.0.0/15"),
            IPNetwork.Parse("198.51.100.0/24"),
            IPNetwork.Parse("203.0.113.0/24"),
            IPNetwork.Parse("224.0.0.0/3"),
        };

        private static readonly IPNetwork[] BlockedV6 =
        {
            IPNetwork.Parse("::/96"),
            IPNetwork.Parse("64:ff9b:1::/48"),
            IPNetwork.Parse("100::/64"),
            IPNetwork.Parse("2001::/32"),
            IPNetwork.Parse("2001:db8::/32"),
            IPNetwork.Parse("fc00::/7"),
            IPNetwork.Parse("fe80::/9"),
            IPNetwork.Parse("ff00::/8"),
        };

        private static readonly IPNetwork Nat64 = IPNetwork.Parse("64:ff9b::/96");
        private static readonly IPNetwork SixToFour = IPNetwork.Parse("2002::/16");

        /// <summary>
        /// Creates a handler that never follows redirects and whose connect callback calls
        /// <see cref="ResolveAsync"/> and connects only to an address it validated.
        /// </summary>
        /// <param name="allowPrivateHosts">When true, non-public names and addresses are allowed.</param>
        /// <param name="resolveHost">The resolver, or null to use the system resolver.</param>
        /// <param name="connectFailed">
        /// Called with the Warning log entry that was just written, each time one validated address cannot be connected,
        /// so a package that keeps its own log buffer can keep the entry too. Null when it keeps none; the failure is
        /// logged either way, and every failure is also kept as the inner exception of the
        /// <see cref="HttpRequestException"/> thrown when no address connects.
        /// </param>
        /// <returns>The handler; the caller owns it.</returns>
        public static SocketsHttpHandler CreateHandler(bool allowPrivateHosts, Func<string, CancellationToken, Task<IReadOnlyList<IPAddress>>>? resolveHost, Action<LogMessage>? connectFailed)
        {
            SocketsHttpHandler handler = new SocketsHttpHandler { AllowAutoRedirect = false };
            handler.ConnectCallback = async (context, cancellationToken) =>
            {
                string host = context.DnsEndPoint.Host;
                IReadOnlyList<IPAddress> addresses = await ResolveAsync(host, allowPrivateHosts, resolveHost, cancellationToken).ConfigureAwait(false);
                List<Exception> failures = new List<Exception>();
                for (int i = 0; i < addresses.Count; i++)
                {
                    Socket socket = new Socket(addresses[i].AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                    try
                    {
                        await socket.ConnectAsync(new IPEndPoint(addresses[i], context.DnsEndPoint.Port), cancellationToken).ConfigureAwait(false);
                        return new NetworkStream(socket, ownsSocket: true);
                    }
                    catch (OperationCanceledException)
                    {
                        socket.Dispose();
                        throw;
                    }
                    catch (SocketException ex)
                    {
                        LogMessage entry = LogMessage.Warning("Could not connect to host " + host + " at " + addresses[i] + "; trying the next validated address.", ex);
                        if (connectFailed != null)
                        {
                            connectFailed(entry);
                        }
                        socket.Dispose();
                        failures.Add(ex);
                    }
                }
                throw new HttpRequestException("No validated address for " + host + " could be reached.", new AggregateException(failures));
            };
            return handler;
        }

        /// <summary>
        /// True for every address a guarded fetch must not reach: unspecified, loopback, private, carrier-grade NAT,
        /// link-local, benchmarking, documentation, relay, multicast, reserved and broadcast IPv4 ranges, and the
        /// IPv6 equivalents, including IPv4 embedded in mapped, compatible, NAT64, 6to4 and Teredo addresses.
        /// </summary>
        /// <param name="address">The address to classify.</param>
        /// <returns>True when the address is not a public internet address.</returns>
        public static bool IsBlockedAddress(IPAddress address)
        {
            if (address == null)
            {
                throw new ArgumentNullException(nameof(address));
            }
            if (address.IsIPv4MappedToIPv6)
            {
                address = address.MapToIPv4();
            }
            if (address.AddressFamily == AddressFamily.InterNetwork)
            {
                return InAnyNetwork(address, BlockedV4);
            }
            if (address.AddressFamily != AddressFamily.InterNetworkV6)
            {
                return true;
            }

            // Judge the embedded IPv4 address for the two supported transition prefixes.
            if (Nat64.Contains(address))
            {
                return InAnyNetwork(new IPAddress(address.GetAddressBytes().AsSpan(12, 4)), BlockedV4);
            }
            if (SixToFour.Contains(address))
            {
                return InAnyNetwork(new IPAddress(address.GetAddressBytes().AsSpan(2, 4)), BlockedV4);
            }
            return InAnyNetwork(address, BlockedV6);
        }

        /// <summary>True for names that never identify a public site.</summary>
        /// <param name="host">The host name.</param>
        /// <returns>True when the name is local, internal or blank.</returns>
        public static bool IsBlockedHostName(string host)
        {
            if (host == null)
            {
                throw new ArgumentNullException(nameof(host));
            }
            string name = host.TrimEnd('.').ToLowerInvariant();
            if (name.Length == 0)
            {
                return true;
            }
            if (IsLocalName(name))
            {
                return true;
            }
            return name.EndsWith(".localhost", StringComparison.Ordinal)
                || name.EndsWith(".local", StringComparison.Ordinal)
                || name.EndsWith(".localdomain", StringComparison.Ordinal)
                || name.EndsWith(".internal", StringComparison.Ordinal)
                || name.EndsWith(".home.arpa", StringComparison.Ordinal)
                || name.EndsWith(".lan", StringComparison.Ordinal);
        }
        /// <summary>
        /// Resolves a host and refuses the answer when any address is not public. A resolver failure is a refusal,
        /// never a pass.
        /// </summary>
        /// <param name="host">The host name or literal address (brackets around an IPv6 literal are allowed).</param>
        /// <param name="allowPrivateHosts">When true, non-public names and addresses are allowed.</param>
        /// <param name="resolveHost">The resolver, or null to use the system resolver.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>The addresses that may be connected to; never empty.</returns>
        /// <exception cref="HttpRequestException">The host is empty, private, unresolvable or has no addresses.</exception>
        public static async Task<IReadOnlyList<IPAddress>> ResolveAsync(string host, bool allowPrivateHosts, Func<string, CancellationToken, Task<IReadOnlyList<IPAddress>>>? resolveHost, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(host))
            {
                throw new HttpRequestException("The host is empty.");
            }
            IPAddress? literal;
            if (IPAddress.TryParse(host.Trim('[', ']'), out literal))
            {
                if (!allowPrivateHosts && IsBlockedAddress(literal))
                {
                    throw new HttpRequestException(HostPrefix + host + " is not a public address.");
                }
                return new IPAddress[] { literal };
            }
            if (!allowPrivateHosts && IsBlockedHostName(host))
            {
                throw new HttpRequestException(HostPrefix + host + " is not a public host name.");
            }
            IReadOnlyList<IPAddress>? addresses;
            try
            {
                if (resolveHost != null)
                {
                    addresses = await resolveHost(host, cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    addresses = await Dns.GetHostAddressesAsync(host, cancellationToken).ConfigureAwait(false);
                }
            }
            catch (SocketException ex)
            {
                LogMessage.Warning(HostPrefix + host + AaDuplicateLiteral1, ex);
                throw new HttpRequestException(HostPrefix + host + AaDuplicateLiteral1, ex);
            }
            catch (ArgumentException ex)
            {
                LogMessage.Warning(HostPrefix + host + " could not be resolved: the name is not valid.", ex);
                throw new HttpRequestException(HostPrefix + host + AaDuplicateLiteral1, ex);
            }
            return ValidateAddresses(addresses, host, allowPrivateHosts);
        }

        private static bool InAnyNetwork(IPAddress address, IPNetwork[] networks)
        {
            for (int i = 0; i < networks.Length; i++)
            {
                if (networks[i].Contains(address)) return true;
            }
            return false;
        }

        private static bool IsLocalName(string name) =>
            string.Equals(name, "localhost", StringComparison.Ordinal)
                || string.Equals(name, "localhost.localdomain", StringComparison.Ordinal)
                || string.Equals(name, "ip6-localhost", StringComparison.Ordinal)
                || string.Equals(name, "ip6-loopback", StringComparison.Ordinal)
                || string.Equals(name, "metadata", StringComparison.Ordinal);

        private static IReadOnlyList<IPAddress> ValidateAddresses(IReadOnlyList<IPAddress>? addresses, string host, bool allowPrivateHosts)
        {
            if (addresses == null || addresses.Count == 0)
            {
                throw new HttpRequestException(HostPrefix + host + " did not resolve to an address.");
            }
            if (!allowPrivateHosts)
            {
                for (int i = 0; i < addresses.Count; i++)
                {
                    if (IsBlockedAddress(addresses[i]))
                    {
                        throw new HttpRequestException(HostPrefix + host + " resolves to a non-public address.");
                    }
                }
            }
            return addresses;
        }
    }
}
