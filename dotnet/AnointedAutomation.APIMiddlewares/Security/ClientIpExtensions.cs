// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using Microsoft.Extensions.DependencyInjection;

namespace AnointedAutomation.APIMiddleware.Security
{
    /// <summary>
    /// Registration for the client IP header (see <see cref="ClientIpHeaderSetting"/>) and the trusted proxies
    /// (see <see cref="TrustedProxySetting"/>).
    /// </summary>
    public static class ClientIpExtensions
    {
        /// <summary>
        /// Names the request header that the host's edge overwrites with the real client address (for example
        /// <c>X-Real-IP</c> behind Railway). Every client IP read in the package then uses it: the IP blacklist, the
        /// invalid endpoint tracker, <c>APIKeyAttribute</c>, bot defense, the form guard, the IP allowlist and the
        /// country block. <c>X-Forwarded-For</c> is never used for identity once this is set. A missing or malformed
        /// header logs a throttled Warning and the socket peer is used. Only set it when every request reaches the
        /// service through that edge: the header is believed as sent, so a client that can reach the service directly
        /// could forge it. Without this call nothing changes.
        /// </summary>
        /// <param name="services">The services.</param>
        /// <param name="headerName">The header name, for example "X-Real-IP".</param>
        /// <returns>The services.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the name is empty or not a valid header name.</exception>
        public static IServiceCollection AddClientIpHeader(this IServiceCollection services, string headerName)
        {
            if (services == null)
            {
                throw new ArgumentNullException(nameof(services));
            }
            ClientIpHeaderSetting.Configure(headerName);
            return services;
        }

        /// <summary>
        /// Names the trusted proxy networks: X-Forwarded-For is read only when the socket peer is in these networks,
        /// and then the right-most hop that is not a trusted proxy is used. Without this call (and without
        /// <see cref="AddClientIpHeader"/>), the proxies registered the ASP.NET way with
        /// <c>ForwardedHeadersOptions.KnownProxies</c> / <c>KnownIPNetworks</c> (<c>KnownNetworks</c> before .NET 10) are
        /// used, except the framework's built-in
        /// loopback defaults; with none of these, X-Forwarded-For is ignored and the socket peer is the client.
        /// </summary>
        /// <param name="services">The services.</param>
        /// <param name="cidrs">The trusted proxy networks, for example "10.0.0.0/8".</param>
        /// <returns>The services.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> or <paramref name="cidrs"/> is null.</exception>
        /// <exception cref="FormatException">Thrown when an entry is not an address or CIDR range.</exception>
        public static IServiceCollection AddTrustedProxies(this IServiceCollection services, params string[] cidrs)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(cidrs);
            TrustedProxySetting.Configure(cidrs);
            return services;
        }
    }
}
