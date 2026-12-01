// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
// Edited 2026-10-28: missing client IP is a throttled Warning (was Critical per request); log lines name method + path.
//Stewarded by Alexander Fields

using AnointedAutomation.APIMiddleware.Security;
using AnointedAutomation.Optimization.Logging;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;

using System;
using System.Linq;

namespace AnointedAutomation.APIMiddleware.Utility
{
    /// <summary>
    /// Utility class for handling API-related operations, particularly IP address extraction.
    /// </summary>
    public class APIUtility
    {
        /// <summary>The address returned when no usable client IP exists (TEST-NET-2, never routable).</summary>
        internal const string UnknownClientIp = "198.51.100.255";

        /// <summary>One "no client IP" warning per 5 minutes, with the count of the ones held back.</summary>
        internal static readonly WindowLogGate MissingIpThrottle = new WindowLogGate(TimeSpan.FromMinutes(5));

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
        /// is given, otherwise the first X-Forwarded-For value, then the socket peer.
        /// </summary>
        private static string? ReadClientIp(HttpContext context, string? clientIpHeader)
        {
            if (!string.IsNullOrWhiteSpace(clientIpHeader))
            {
                System.Net.IPAddress? resolved = ClientIpResolver.ResolveFromHeader(context, clientIpHeader.Trim());
                return resolved == null ? null : resolved.ToString();
            }
            string? ipAddress = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (string.IsNullOrEmpty(ipAddress))
            {
                // Null-conditional: RemoteIpAddress is null for IP-less requests (DefaultHttpContext /
                // TestServer / some health checks).
                ipAddress = context.Connection.RemoteIpAddress?.ToString();
            }
            return ipAddress;
        }

        /// <summary>
        /// Gets the client's public IP address from an HttpContext.
        /// </summary>
        /// <param name="context">The HTTP context containing request information.</param>
        /// <returns>The client's IP address, or a default IP if unable to determine.</returns>
        /// <remarks>
        /// This method checks the X-Forwarded-For header first, then falls back to the remote IP address.
        /// If the IP is ::1 (localhost) or if an error occurs, returns 198.51.100.255. When a client IP header is
        /// configured (<see cref="ClientIpHeaderSetting"/>), only that header is used instead of X-Forwarded-For.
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
        /// With a header, X-Forwarded-For is never read: a missing or malformed header logs a throttled Warning and the
        /// remote IP address is used. If the IP is ::1 (localhost) or if an error occurs, returns 198.51.100.255.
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

                if (string.Equals(ipAddress, "::1", StringComparison.Ordinal))
                {
                    // Localhost loopback = a real but local connection (dev / same-host health checks); benign.
                    IPBlacklistMiddleware.AddLog(
                        LogMessage.Info($"Localhost (::1) client IP for {DescribeRequest(context)}; using {UnknownClientIp}")
                    );
                    return UnknownClientIp;
                }

                return ipAddress;
            }
            catch (System.Exception ex)
            {
                IPBlacklistMiddleware.AddLog(
                    LogMessage.Error($"APIUtility.GetClientPublicIPAddress: reading the client IP for {DescribeRequest(context)} failed; using {UnknownClientIp}", ex)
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
        /// This method checks the X-Forwarded-For header first, then falls back to the remote IP address.
        /// If the IP is ::1 (localhost) or if invalid, returns 198.51.100.255. When a client IP header is
        /// configured (<see cref="ClientIpHeaderSetting"/>), only that header is used instead of X-Forwarded-For.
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
        /// With a header, X-Forwarded-For is never read: a missing or malformed header logs a throttled Warning and the
        /// remote IP address is used. If the IP is ::1 (localhost) or if invalid, returns 198.51.100.255.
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

            // Localhost loopback = a real but local connection (dev / same-host health checks); benign.
            if (ipAddress.Equals("::1"))
            {
                IPBlacklistMiddleware.AddLog(
                    LogMessage.Info($"Localhost (::1) client IP for {DescribeRequest(context.HttpContext)}; using {UnknownClientIp}")
                );
                return UnknownClientIp;
            }

            return ipAddress;
        }
    }
}
