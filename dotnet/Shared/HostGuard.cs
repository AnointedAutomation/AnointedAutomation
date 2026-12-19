// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Shared
{
    /// <summary>
    /// The one outbound host guard shared by every package that fetches a URL chosen by someone else (the SEO audit,
    /// the Web Bot Auth key directory). It refuses loopback, private, link-local, documentation, multicast and other
    /// non-public addresses and names, and builds a handler whose connect callback resolves once, validates every
    /// answer and connects to the address it validated, so DNS rebinding cannot move a connection to a private
    /// target. Compiled into each package as a linked source file, so no package references another for it.
    /// </summary>
    internal static class HostGuard
    {

        private const string HostPrefix = "The host ";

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
        internal static SocketsHttpHandler CreateHandler(bool allowPrivateHosts, Func<string, CancellationToken, Task<IReadOnlyList<IPAddress>>>? resolveHost, Action<LogMessage>? connectFailed)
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
        internal static bool IsBlockedAddress(IPAddress address)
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
                return IsBlockedIPv4(address.GetAddressBytes());
            }
            if (address.AddressFamily == AddressFamily.InterNetworkV6)
            {
                return IsBlockedIPv6(address.GetAddressBytes());
            }
            return true;
        }

        /// <summary>True for names that never identify a public site.</summary>
        /// <param name="host">The host name.</param>
        /// <returns>True when the name is local, internal or blank.</returns>
        internal static bool IsBlockedHostName(string host)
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
            if (IsReservedHostName(name))
            {
                return true;
            }
            return IsReservedHostSuffix(name);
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
        internal static async Task<IReadOnlyList<IPAddress>> ResolveAsync(string host, bool allowPrivateHosts, Func<string, CancellationToken, Task<IReadOnlyList<IPAddress>>>? resolveHost, CancellationToken cancellationToken)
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
            IReadOnlyList<IPAddress>? addresses = await ResolveHostAsync(host, resolveHost, cancellationToken).ConfigureAwait(false);
            if (addresses == null || addresses.Count == 0)
            {
                throw new HttpRequestException(HostPrefix + host + " did not resolve to an address.");
            }
            if (!allowPrivateHosts)
            {
                EnsurePublicAddresses(host, addresses);
            }
            return addresses;
        }

        private static byte[]? EmbeddedIPv4(byte[] groups)
        {
            if (groups[0] == 0 && groups[1] == 0x64 && groups[2] == 0xFF && groups[3] == 0x9B && OnlyZeros(groups, 4, 12))
            {
                return new byte[] { groups[12], groups[13], groups[14], groups[15] };
            }
            if (groups[0] == 0x20 && groups[1] == 0x02)
            {
                return new byte[] { groups[2], groups[3], groups[4], groups[5] };
            }
            return null;
        }

        private static void EnsurePublicAddresses(string host, IReadOnlyList<IPAddress> addresses)
        {
            for (int i = 0; i < addresses.Count; i++)
            {
                if (IsBlockedAddress(addresses[i]))
                {
                    throw new HttpRequestException(HostPrefix + host + " resolves to a non-public address.");
                }
            }
        }

        private static bool IsBlockedIPv4(byte[] octets)
        {
            return IsBlockedIPv4Local(octets) || IsBlockedIPv4Reserved(octets) || octets[0] >= 224;
        }

        private static bool IsBlockedIPv4Local(byte[] octets)
        {
            if (octets[0] == 0 || octets[0] == 10 || octets[0] == 127)
            {
                return true;
            }
            if (octets[0] == 100 && (octets[1] & 0xC0) == 64)
            {
                return true;
            }
            if (octets[0] == 169 && octets[1] == 254)
            {
                return true;
            }
            return IsPrivate172Or192(octets);
        }

        private static bool IsBlockedIPv4Reserved(byte[] octets)
        {
            if (IsReserved192(octets))
            {
                return true;
            }
            if (octets[0] == 198 && (octets[1] & 0xFE) == 18)
            {
                return true;
            }
            return IsDocumentationIPv4(octets);
        }

        private static bool IsBlockedIPv6(byte[] groups)
        {
            byte[]? embedded = EmbeddedIPv4(groups);
            if (embedded != null)
            {
                return IsBlockedAddress(new IPAddress(embedded));
            }
            return IsBlockedIPv6Reserved(groups)
                || OnlyZeros(groups, 0, 12)
                || IsBlockedIPv6Local(groups);
        }

        private static bool IsBlockedIPv6Local(byte[] groups)
        {
            return (groups[0] & 0xFE) == 0xFC
                || (groups[0] == 0xFE && (groups[1] & 0xC0) == 0x80)
                || (groups[0] == 0xFE && (groups[1] & 0xC0) == 0xC0)
                || groups[0] == 0xFF;
        }

        private static bool IsBlockedIPv6Reserved(byte[] groups)
        {
            if (groups[0] == 0 && groups[1] == 0x64 && groups[2] == 0xFF && groups[3] == 0x9B && groups[4] == 0 && groups[5] == 1)
            {
                return true;
            }
            if (IsTeredoOrDocumentation(groups))
            {
                return true;
            }
            return groups[0] == 0x01 && OnlyZeros(groups, 1, 8);
        }

        private static bool IsDocumentationIPv4(byte[] octets)
        {
            if (octets[0] == 198 && octets[1] == 51 && octets[2] == 100)
            {
                return true;
            }
            return octets[0] == 203 && octets[1] == 0 && octets[2] == 113;
        }

        private static bool IsPrivate172Or192(byte[] octets)
        {
            if (octets[0] == 172 && (octets[1] & 0xF0) == 16)
            {
                return true;
            }
            return octets[0] == 192 && octets[1] == 168;
        }

        private static bool IsReserved192(byte[] octets)
        {
            if (octets[0] != 192)
            {
                return false;
            }
            if (octets[1] == 0)
            {
                return octets[2] == 0 || octets[2] == 2;
            }
            return octets[1] == 88 && octets[2] == 99;
        }

        private static bool IsReservedHostName(string name)
        {
            return string.Equals(name, "localhost", StringComparison.Ordinal)
                || string.Equals(name, "localhost.localdomain", StringComparison.Ordinal)
                || string.Equals(name, "ip6-localhost", StringComparison.Ordinal)
                || string.Equals(name, "ip6-loopback", StringComparison.Ordinal)
                || string.Equals(name, "metadata", StringComparison.Ordinal);
        }

        private static bool IsReservedHostSuffix(string name)
        {
            return name.EndsWith(".localhost", StringComparison.Ordinal)
                || name.EndsWith(".local", StringComparison.Ordinal)
                || name.EndsWith(".localdomain", StringComparison.Ordinal)
                || name.EndsWith(".internal", StringComparison.Ordinal)
                || name.EndsWith(".home.arpa", StringComparison.Ordinal)
                || name.EndsWith(".lan", StringComparison.Ordinal);
        }

        private static bool IsTeredoOrDocumentation(byte[] groups)
        {
            if (groups[0] != 0x20 || groups[1] != 0x01)
            {
                return false;
            }
            if (groups[2] == 0 && groups[3] == 0)
            {
                return true;
            }
            return groups[2] == 0x0D && groups[3] == 0xB8;
        }

        private static bool OnlyZeros(byte[] bytes, int start, int end)
        {
            for (int i = start; i < end; i++)
            {
                if (bytes[i] != 0)
                {
                    return false;
                }
            }
            return true;
        }

        private static async Task<IReadOnlyList<IPAddress>?> ResolveHostAsync(string host, Func<string, CancellationToken, Task<IReadOnlyList<IPAddress>>>? resolveHost, CancellationToken cancellationToken)
        {
            try
            {
                if (resolveHost != null)
                {
                    return await resolveHost(host, cancellationToken).ConfigureAwait(false);
                }
                return await Dns.GetHostAddressesAsync(host, cancellationToken).ConfigureAwait(false);
            }
            catch (SocketException ex)
            {
                LogMessage.Warning(HostPrefix + host + " could not be resolved.", ex);
                throw new HttpRequestException(HostPrefix + host + " could not be resolved.", ex);
            }
            catch (ArgumentException ex)
            {
                LogMessage.Warning(HostPrefix + host + " could not be resolved: the name is not valid.", ex);
                throw new HttpRequestException(HostPrefix + host + " could not be resolved.", ex);
            }
        }

    }
}
