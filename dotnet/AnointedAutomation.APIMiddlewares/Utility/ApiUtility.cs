// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
// Edited 2026-10-28: missing client IP is a throttled Warning (was Critical per request); log lines name method + path.
//Stewarded by Alexander Fields

using AnointedAutomation.APIMiddleware.Security;
using AnointedAutomation.Logging;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Primitives;

using System;
using System.Net;

namespace AnointedAutomation.APIMiddleware.Utility
{
    /// <summary>
    /// Utility class for handling API-related operations, particularly IP address extraction.
    /// </summary>
    public static class ApiUtility
    {
        /// <summary>The address returned when no usable client IP exists (TEST-NET-2, never routable).</summary>
        internal const string UnknownClientIp = "198.51.100.255";

        /// <summary>One "no client IP" warning per 5 minutes, with the count of the ones held back.</summary>
        internal static readonly WindowLogGate MissingIpThrottle = new WindowLogGate(TimeSpan.FromMinutes(5));

        /// <summary>One "X-Forwarded-For claims a private address" warning per 5 minutes, with the count held back.</summary>
        internal static readonly WindowLogGate SpoofedHeaderThrottle = new WindowLogGate(TimeSpan.FromMinutes(5));

        /// <summary>
        /// Gets the client's public IP address from an HttpContext.
        /// </summary>
        /// <param name="context">The HTTP context containing request information.</param>
        /// <returns>The client's IP address, or a default IP if unable to determine.</returns>
        /// <remarks>
        /// X-Forwarded-For is read only through <see cref="ClientIpExtensions.AddTrustedProxies"/>; without that (and
        /// without a client IP header, see <see cref="ClientIpHeaderSetting"/>) the socket peer is the client. A
        /// loopback, private, link-local or unspecified address, or an error, returns 198.51.100.255.
        /// </remarks>
        public static string GetClientPublicIPAddress(HttpContext context)
        {
            return GetClientPublicIPAddress(context, ClientIpHeaderSetting.Current);
        }

        /// <summary>
        /// Gets the client's public IP address from an HttpContext, reading the named header when one is given.
        /// </summary>
        /// <param name="context">The HTTP context containing request information.</param>
        /// <param name="clientIpHeader">The header the host's edge overwrites with the real client address (for example "X-Real-IP"), or null for the X-Forwarded-For behavior.</param>
        /// <returns>The client's IP address, or a default IP if unable to determine.</returns>
        /// <remarks>
        /// With a header, X-Forwarded-For is never read: a missing, malformed or non-public header logs a throttled
        /// Warning and the remote IP address is used. Without one, X-Forwarded-For is read only through
        /// <see cref="ClientIpExtensions.AddTrustedProxies"/>. A loopback, private, link-local or unspecified address,
        /// or an error, returns 198.51.100.255.
        /// </remarks>
        public static string GetClientPublicIPAddress(HttpContext context, string? clientIpHeader)
        {
            try
            {
                string? ipAddress = ReadClientIp(context, clientIpHeader);

                if (string.IsNullOrEmpty(ipAddress))
                {
                    // NULL/empty = no socket peer at all (no X-Forwarded-For and a null RemoteIpAddress).
                    LogMissingClientIp(context);
                    return UnknownClientIp;
                }

                IPAddress? parsedAddress;
                if (IPAddress.TryParse(ipAddress, out parsedAddress) && ClientIpResolver.IsNonPublic(parsedAddress))
                {
                    // Loopback, private, link-local or unspecified = a real but local connection (dev / same-host
                    // health checks) or a proxy header; never a public client.
                    IPBlacklistMiddleware.AddLog(
                        LogMessage.Info($"Non-public client IP {AddressLog.ForLog(ipAddress)} for {DescribeRequest(context)}; using {UnknownClientIp}")
                    );
                    return UnknownClientIp;
                }

                return ipAddress;
            }
            catch (System.Exception ex) when (ExceptionPolicy.CanRecover(ex))
            {
                IPBlacklistMiddleware.AddLog(
                    LogMessage.Error($"Client address lookup failed for {DescribeRequest(context)}; using the unknown client sentinel. {AddressLog.DescribeFailure(ex)}")
                );
                return UnknownClientIp;
            }
        }

        /// <summary>
        /// Gets the client's public IP address from an ActionExecutingContext.
        /// </summary>
        /// <param name="context">The action executing context containing request information.</param>
        /// <returns>The client's IP address, or a default IP if unable to determine.</returns>
        /// <remarks>
        /// X-Forwarded-For is read only through <see cref="ClientIpExtensions.AddTrustedProxies"/>; without that (and
        /// without a client IP header, see <see cref="ClientIpHeaderSetting"/>) the socket peer is the client. A
        /// loopback, private, link-local or unspecified address, or an error, returns 198.51.100.255.
        /// </remarks>
        public static string GetClientPublicIPAddress(ActionExecutingContext context)
        {
            return GetClientPublicIPAddress(context, ClientIpHeaderSetting.Current);
        }

        /// <summary>
        /// Gets the client's public IP address from an ActionExecutingContext, reading the named header when one is given.
        /// </summary>
        /// <param name="context">The action executing context containing request information.</param>
        /// <param name="clientIpHeader">The header the host's edge overwrites with the real client address (for example "X-Real-IP"), or null for the X-Forwarded-For behavior.</param>
        /// <returns>The client's IP address, or a default IP if unable to determine.</returns>
        /// <remarks>
        /// With a header, X-Forwarded-For is never read: a missing, malformed or non-public header logs a throttled
        /// Warning and the remote IP address is used. Without one, X-Forwarded-For is read only through
        /// <see cref="ClientIpExtensions.AddTrustedProxies"/>. A loopback, private, link-local or unspecified address,
        /// or an error, returns 198.51.100.255.
        /// </remarks>
        public static string GetClientPublicIPAddress(ActionExecutingContext context, string? clientIpHeader)
        {
            string? ipAddress = ReadClientIp(context.HttpContext, clientIpHeader);

            // NULL/empty = no socket peer at all.
            if (string.IsNullOrEmpty(ipAddress))
            {
                LogMissingClientIp(context.HttpContext);
                return UnknownClientIp;
            }

            // Loopback, private, link-local or unspecified = a local connection or a proxy header; never a public client.
            IPAddress? parsedAddress;
            if (IPAddress.TryParse(ipAddress, out parsedAddress) && ClientIpResolver.IsNonPublic(parsedAddress))
            {
                IPBlacklistMiddleware.AddLog(
                    LogMessage.Info($"Non-public client IP {AddressLog.ForLog(ipAddress)} for {DescribeRequest(context.HttpContext)}; using {UnknownClientIp}")
                );
                return UnknownClientIp;
            }

            return ipAddress;
        }

        /// <summary>
        /// "METHOD /path" for log lines (no query string, which can carry tokens). Never throws.
        /// </summary>
        /// <param name="context">The request, or null.</param>
        /// <returns>The description.</returns>
        internal static string DescribeRequest(HttpContext? context)
        {
            if (context == null || context.Request == null)
            {
                return "(no HttpContext)";
            }
            return $"{context.Request.Method} {context.Request.Path}";
        }

        /// <summary>
        /// Records a request that carried no client IP at all. Not an outage (health checks, Unix-socket fronting,
        /// in-memory hosts), so it is a Warning, at most once per window, with the number held back.
        /// </summary>
        /// <param name="context">The request.</param>
        private static void LogMissingClientIp(HttpContext? context)
        {
            if (!MissingIpThrottle.TryEnter(DateTime.UtcNow, out int suppressed))
            {
                return;
            }
            IPBlacklistMiddleware.AddLog(
                LogMessage.Warning(
                    $"APIUtility.GetClientPublicIPAddress: no client IP for {DescribeRequest(context)} (no X-Forwarded-For, null RemoteIpAddress); using {UnknownClientIp}. "
                    + $"{suppressed} more in the previous {MissingIpThrottle.Window.TotalMinutes:0} min were not logged."
                )
            );
        }

        /// <summary>
        /// The raw client IP text: the named header (normalized, with the socket peer as the logged fallback) when one
        /// is given, otherwise the resolver's answer, which reads X-Forwarded-For only from a trusted proxy and never
        /// believes a forwarded loopback, private or link-local claim.
        /// </summary>
        private static string? ReadClientIp(HttpContext context, string? clientIpHeader)
        {
            if (!string.IsNullOrWhiteSpace(clientIpHeader))
            {
                IPAddress? resolvedHeader = ClientIpResolver.ResolveFromHeader(context, clientIpHeader.Trim());
                return resolvedHeader == null ? null : resolvedHeader.ToString();
            }
            IPAddress? resolved = ClientIpResolver.Resolve(context, TrustedProxySetting.Current, false, null, null);
            if (!StringValues.IsNullOrEmpty(context.Request.Headers["X-Forwarded-For"]))
            {
                // A trusted proxy forwarding a loopback or private claim is spoofed: no real visitor arrives from
                // such an address, so the claim decides nothing and the peer that delivered the request is the client.
                IPAddress? peer = ClientIpResolver.Normalize(context.Connection.RemoteIpAddress);
                if (resolved != null && ClientIpResolver.IsNonPublic(resolved) && !resolved.Equals(peer))
                {
                    resolved = peer;
                }
                WarnIfSpoofedForwardedFor(context, resolved);
            }
            // Null = no socket peer at all (RemoteIpAddress is null for IP-less requests: DefaultHttpContext /
            // TestServer / some health checks).
            return resolved == null ? null : ClientIpResolver.Normalize(resolved).ToString();
        }

        /// <summary>
        /// Warns once per window when X-Forwarded-For claims a loopback or private address, since only a spoofing
        /// probe (or a broken edge) sends one and the claim was ignored.
        /// </summary>
        /// <param name="context">The request.</param>
        /// <param name="resolved">The address that was actually used, or null.</param>
        private static void WarnIfSpoofedForwardedFor(HttpContext context, IPAddress? resolved)
        {
            string raw = context.Request.Headers["X-Forwarded-For"].ToString();
            foreach (string entry in raw.Split(','))
            {
                IPAddress? parsed;
                if (!IPAddress.TryParse(entry.Trim(), out parsed) || !ClientIpResolver.IsNonPublic(parsed))
                {
                    continue;
                }
                if (SpoofedHeaderThrottle.TryEnter(DateTime.UtcNow, out int suppressed))
                {
                    IPBlacklistMiddleware.AddLog(
                        LogMessage.Warning(
                            "APIUtility: X-Forwarded-For claims a loopback or private address for " + DescribeRequest(context)
                            + " (forwarding chain " + AddressLog.ForLog(raw) + "); ignored, using " + (resolved == null ? "(none)" : AddressLog.ForLog(resolved.ToString()))
                            + ". Possible spoofing probe. " + suppressed + " more in the previous 5 min were not logged."
                        )
                    );
                }
                return;
            }
        }
    }
}
