// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Sockets;
using AnointedAutomation.APIMiddleware.Utility;
using AnointedAutomation.Optimization.Logging;
using Microsoft.AspNetCore.Http;

namespace AnointedAutomation.APIMiddleware.Security
{
    /// <summary>
    /// Resolves the client IP, trusting forwarded headers only from trusted proxies, or, when a client IP header is
    /// named (see <see cref="ClientIpHeaderSetting"/>), reading only that header.
    /// </summary>
    public static class ClientIpResolver
    {
        /// <summary>One "client IP header missing or malformed" warning per 5 minutes, with the count of the ones held back.</summary>
        internal static readonly WindowLogGate HeaderProblemThrottle = new WindowLogGate(TimeSpan.FromMinutes(5));

        /// <summary>Gets Cloudflare's edge ranges as shipped with the package, the only peers whose CF-Connecting-IP is used by default.</summary>
        public static IpNetworkList CloudflareEdge { get; } = IpNetworkList.Parse(IpProviderPresets.GetShippedRanges(IpProviderPresets.Cloudflare));

        /// <summary>
        /// The ranges that are never a public client: unspecified, loopback, shared (the RFC 6598 100.64.0.0/10 CGNAT
        /// space), private and link-local, IPv4 and IPv6. The only copy in the package: bot defense and the country
        /// block read it from here through <see cref="IsNonPublic"/> and this list, so every rule agrees.
        /// </summary>
        internal static readonly IReadOnlyList<string> NonPublicRanges = new string[]
        {
            "0.0.0.0/8", "10.0.0.0/8", "100.64.0.0/10", "127.0.0.0/8", "169.254.0.0/16", "172.16.0.0/12", "192.168.0.0/16",
            "::", "::1", "fc00::/7", "fe80::/10"
        };

        /// <summary><see cref="NonPublicRanges"/> parsed for matching.</summary>
        private static readonly IpNetworkList NonPublicNetworks = IpNetworkList.Parse(NonPublicRanges);

        /// <summary>
        /// Resolves the client IP. The direct peer is the answer unless it is a trusted proxy; then
        /// CF-Connecting-IP (when enabled and the peer is a Cloudflare edge, see <see cref="CloudflareEdge"/>) or the
        /// right-most untrusted X-Forwarded-For entry is used.
        /// </summary>
        /// <param name="context">The request.</param>
        /// <param name="trustedProxies">The trusted proxies.</param>
        /// <param name="honorCfConnectingIp">Whether CF-Connecting-IP may be used.</param>
        /// <returns>The client IP, or null when the request has no peer address.</returns>
        public static IPAddress? Resolve(HttpContext context, IpNetworkList? trustedProxies, bool honorCfConnectingIp)
        {
            return Resolve(context, trustedProxies, honorCfConnectingIp, CloudflareEdge);
        }

        /// <summary>
        /// Resolves the client IP. The direct peer is the answer unless it is a trusted proxy; then
        /// CF-Connecting-IP (when enabled and the peer is in <paramref name="cloudflareRanges"/>) or the right-most
        /// untrusted X-Forwarded-For entry is used. Any other trusted proxy (another CDN, a load balancer) passes the
        /// header through from the client, so it is only believed from Cloudflare itself.
        /// </summary>
        /// <param name="context">The request.</param>
        /// <param name="trustedProxies">The trusted proxies.</param>
        /// <param name="honorCfConnectingIp">Whether CF-Connecting-IP may be used.</param>
        /// <param name="cloudflareRanges">The Cloudflare edge ranges (for example a refreshed list).</param>
        /// <returns>The client IP, or null when the request has no peer address.</returns>
        /// <exception cref="ArgumentNullException">Thrown when CF-Connecting-IP is honored and <paramref name="cloudflareRanges"/> is null.</exception>
        public static IPAddress? Resolve(HttpContext context, IpNetworkList? trustedProxies, bool honorCfConnectingIp, IpNetworkList? cloudflareRanges)
        {
            return Resolve(context, trustedProxies, honorCfConnectingIp, cloudflareRanges, ClientIpHeaderSetting.Current);
        }

        /// <summary>
        /// Resolves the client IP. With <paramref name="clientIpHeader"/> set, that header is the answer (see
        /// <see cref="ClientIpHeaderSetting"/>): <c>X-Forwarded-For</c>, <c>CF-Connecting-IP</c> and the trusted proxy list are
        /// not used. A missing or malformed header logs a throttled Warning and the socket peer is returned. With it null
        /// or empty this behaves as the overload without a header.
        /// </summary>
        /// <param name="context">The request.</param>
        /// <param name="trustedProxies">The trusted proxies.</param>
        /// <param name="honorCfConnectingIp">Whether CF-Connecting-IP may be used.</param>
        /// <param name="cloudflareRanges">The Cloudflare edge ranges (for example a refreshed list).</param>
        /// <param name="clientIpHeader">The header the host's edge overwrites with the client address, or null.</param>
        /// <returns>The client IP, or null when the request has no usable address.</returns>
        /// <exception cref="ArgumentNullException">Thrown when CF-Connecting-IP is honored and <paramref name="cloudflareRanges"/> is null.</exception>
        public static IPAddress? Resolve(HttpContext context, IpNetworkList? trustedProxies, bool honorCfConnectingIp, IpNetworkList? cloudflareRanges, string? clientIpHeader)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (!string.IsNullOrWhiteSpace(clientIpHeader))
            {
                return ResolveFromHeader(context, clientIpHeader.Trim());
            }
            if (honorCfConnectingIp && cloudflareRanges == null)
            {
                throw new ArgumentNullException(nameof(cloudflareRanges));
            }
            IPAddress? peer = context.Connection.RemoteIpAddress;
            if (peer == null || trustedProxies == null || !trustedProxies.Contains(peer))
            {
                return peer;
            }
            if (honorCfConnectingIp && cloudflareRanges != null && cloudflareRanges.Contains(peer))
            {
                string cf = context.Request.Headers["CF-Connecting-IP"].ToString();
                IPAddress? cfAddress;
                if (TryParseEntry(cf, out cfAddress))
                {
                    return cfAddress;
                }
            }
            string forwarded = context.Request.Headers["X-Forwarded-For"].ToString();
            if (string.IsNullOrWhiteSpace(forwarded))
            {
                return peer;
            }
            string[] entries = forwarded.Split(',');
            IPAddress? leftMost = null;
            for (int i = entries.Length - 1; i >= 0; i--)
            {
                IPAddress? parsed;
                if (!TryParseEntry(entries[i], out parsed))
                {
                    // A garbled hop cannot be trusted past; stop at the last good address we know of.
                    return leftMost != null ? leftMost : peer;
                }
                if (!trustedProxies.Contains(parsed))
                {
                    return parsed;
                }
                leftMost = parsed;
            }
            return leftMost != null ? leftMost : peer;
        }

        /// <summary>
        /// Reads the client IP from the header the host's edge overwrites. The one implementation behind every client
        /// IP read when a header is named, so records and bans agree. Mapped IPv4 becomes plain IPv4, brackets, ports and
        /// IPv6 scope ids are stripped. A missing or malformed value (including a list of addresses) falls back to the
        /// socket peer with a throttled Warning. <c>X-Forwarded-For</c> is never read.
        /// </summary>
        /// <param name="context">The request.</param>
        /// <param name="headerName">The header name.</param>
        /// <returns>The client IP, the socket peer when the header is unusable, or null when there is neither.</returns>
        internal static IPAddress? ResolveFromHeader(HttpContext context, string headerName)
        {
            string problem;
            string raw = context.Request.Headers[headerName].ToString();
            if (string.IsNullOrWhiteSpace(raw))
            {
                problem = "is missing";
            }
            else if (TryParseSingleAddress(raw, out IPAddress? parsed))
            {
                if (!IsNonPublic(parsed))
                {
                    return Normalize(parsed);
                }
                // A loopback or private address is never the visitor: a spoofing probe (or a broken edge) sent it.
                problem = "claims a loopback or private address ('" + raw + "')";
            }
            else
            {
                problem = "is not a single IP address";
            }
            IPAddress? peer = Normalize(context.Connection.RemoteIpAddress);
            if (HeaderProblemThrottle.TryEnter(DateTime.UtcNow, out int suppressed))
            {
                IPBlacklistMiddleware.AddLog(
                    LogMessage.Warning(
                        $"ClientIpResolver.ResolveFromHeader: client IP header {headerName} {problem} for {APIUtility.DescribeRequest(context)}; "
                        + $"using the socket peer {(peer == null ? "(none)" : peer.ToString())}. If this repeats, the host's edge is not setting it on every request. "
                        + $"{suppressed} more in the previous {HeaderProblemThrottle.Window.TotalMinutes:0} min were not logged."
                    )
                );
            }
            return peer;
        }

        /// <summary>
        /// Whether the address is loopback, shared (100.64.0.0/10), private, link-local or unspecified, so it is never
        /// a public client.
        /// </summary>
        /// <param name="address">The address.</param>
        /// <returns>True when the normalized address is in a non-public network.</returns>
        public static bool IsNonPublic(IPAddress address)
        {
            return NonPublicNetworks.Contains(Normalize(address));
        }

        /// <summary>
        /// Canonical form for keys: IPv4 mapped into IPv6 becomes IPv4 and an IPv6 scope id is dropped.
        /// </summary>
        /// <param name="address">The address, or null.</param>
        /// <returns>The canonical address, or null.</returns>
        [return: NotNullIfNotNull(nameof(address))]
        internal static IPAddress? Normalize(IPAddress? address)
        {
            if (address == null)
            {
                return null;
            }
            if (address.IsIPv4MappedToIPv6)
            {
                return address.MapToIPv4();
            }
            if (address.AddressFamily == AddressFamily.InterNetworkV6 && address.ScopeId != 0)
            {
                return new IPAddress(address.GetAddressBytes());
            }
            return address;
        }

        /// <summary>
        /// Parses one address, with an optional port or brackets, and nothing looser: a dotted IPv4 must have four
        /// parts (so "1" or "127.1" are rejected) and a list is rejected.
        /// </summary>
        private static bool TryParseSingleAddress(string text, [NotNullWhen(true)] out IPAddress? address)
        {
            if (!TryParseEntry(text, out address))
            {
                return false;
            }
            if (address.AddressFamily == AddressFamily.InterNetwork)
            {
                string value = text.Trim();
                int colon = value.IndexOf(':');
                if (colon >= 0)
                {
                    value = value.Substring(0, colon);
                }
                return value.Split('.').Length == 4;
            }
            return true;
        }

        /// <summary>
        /// Whether the direct peer is a trusted proxy.
        /// </summary>
        /// <param name="context">The request.</param>
        /// <param name="trustedProxies">The trusted proxies.</param>
        /// <returns>True when the peer is trusted.</returns>
        public static bool IsPeerTrusted(HttpContext context, IpNetworkList? trustedProxies)
        {
            ArgumentNullException.ThrowIfNull(context);
            IPAddress? peer = context.Connection.RemoteIpAddress;
            return peer != null && trustedProxies != null && trustedProxies.Contains(peer);
        }

        /// <summary>
        /// Whether the direct peer is both a trusted proxy and a Cloudflare edge address, the only peer whose
        /// Cloudflare headers (CF-Connecting-IP, CF-IPCountry) are believed. Any other proxy may pass a client's
        /// forged copy through unchanged.
        /// </summary>
        /// <param name="context">The request.</param>
        /// <param name="trustedProxies">The trusted proxies.</param>
        /// <param name="cloudflareRanges">The Cloudflare edge ranges (for example a refreshed list).</param>
        /// <returns>True when the peer is a trusted Cloudflare edge.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="cloudflareRanges"/> is null.</exception>
        public static bool IsPeerCloudflare(HttpContext context, IpNetworkList? trustedProxies, IpNetworkList cloudflareRanges)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(cloudflareRanges);
            IPAddress? peer = context.Connection.RemoteIpAddress;
            return peer != null && IsPeerTrusted(context, trustedProxies) && cloudflareRanges.Contains(peer);
        }

        /// <summary>
        /// Parses one header entry, tolerating a port ("1.2.3.4:80", "[2001:db8::1]:80").
        /// </summary>
        /// <param name="text">The entry.</param>
        /// <param name="address">The parsed address.</param>
        /// <returns>True when parsed.</returns>
        internal static bool TryParseEntry(string? text, [NotNullWhen(true)] out IPAddress? address)
        {
            address = null;
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }
            string value = text.Trim();
            if (value.StartsWith("[", StringComparison.Ordinal))
            {
                int close = value.IndexOf(']');
                if (close < 0)
                {
                    return false;
                }
                value = value.Substring(1, close - 1);
            }
            else
            {
                int firstColon = value.IndexOf(':');
                if (firstColon >= 0 && firstColon == value.LastIndexOf(':'))
                {
                    value = value.Substring(0, firstColon);
                }
            }
            return IPAddress.TryParse(value, out address);
        }
    }
}
