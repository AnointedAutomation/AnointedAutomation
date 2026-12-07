// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Collections.Generic;

namespace AnointedAutomation.APIMiddleware.Security
{
    /// <summary>
    /// The process-wide trusted proxies: X-Forwarded-For is read only when the socket peer is in
    /// <see cref="Current"/>, and then the right-most hop that is not a trusted proxy is the client.
    /// </summary>
    public static class TrustedProxySetting
    {
        /// <summary>Gets the trusted proxy networks, or null when no proxy is trusted (the default: X-Forwarded-For is ignored).</summary>
        public static IpNetworkList? Current { get; private set; }

        /// <summary>
        /// Sets the trusted proxy networks, replacing any previous list; an empty list trusts no proxy but still
        /// counts as configured.
        /// </summary>
        /// <param name="cidrs">The trusted proxy networks, for example "10.0.0.0/8".</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="cidrs"/> is null.</exception>
        /// <exception cref="FormatException">Thrown when an entry is not an address or CIDR range.</exception>
        public static void Configure(IEnumerable<string> cidrs)
        {
            ArgumentNullException.ThrowIfNull(cidrs);
            Current = IpNetworkList.Parse(cidrs);
        }

        /// <summary>Clears the setting, so no proxy is trusted again (tests).</summary>
        public static void Reset()
        {
            Current = null;
        }
    }
}
