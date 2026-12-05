// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Threading;

namespace AnointedAutomation.APIMiddleware.Security
{
    /// <summary>
    /// The process-wide client IP header: the one place that says which request header carries the real client
    /// address when the host's edge overwrites it (for example <c>X-Real-IP</c> behind Railway). Every client IP read in
    /// this package goes through it, so <c>APIUtility</c> (the blacklist, the invalid endpoint tracker
    /// and <c>APIKeyAttribute</c>) and <c>ClientIpResolver</c> (bot defense, the form guard, the IP
    /// allowlist and the country block) see the same address and bans and records agree. Nothing is set by default.
    /// </summary>
    public static class ClientIpHeaderSetting
    {
        private static string? _current;

        /// <summary>Gets the configured header name, or null when none is set (the default behavior).</summary>
        public static string? Current
        {
            get { return Volatile.Read(ref _current); }
        }

        /// <summary>
        /// Sets the process-wide client IP header. Calling it again replaces the value.
        /// </summary>
        /// <param name="headerName">The header the host's edge overwrites with the real client address, for example "X-Real-IP".</param>
        /// <exception cref="ArgumentException">Thrown when the name is empty or not a valid HTTP header name.</exception>
        public static void Configure(string headerName)
        {
            Volatile.Write(ref _current, Normalize(headerName));
        }

        /// <summary>
        /// Checks a header name and returns it trimmed.
        /// </summary>
        /// <param name="headerName">The name.</param>
        /// <returns>The trimmed name.</returns>
        /// <exception cref="ArgumentException">Thrown when the name is empty or not a valid HTTP header name.</exception>
        public static string Normalize(string headerName)
        {
            if (string.IsNullOrWhiteSpace(headerName))
            {
                throw new ArgumentException("The client IP header name must not be empty.", nameof(headerName));
            }
            string name = headerName.Trim();
            foreach (char c in name)
            {
                bool token = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || "!#$%&'*+-.^_`|~".IndexOf(c) >= 0;
                if (!token)
                {
                    throw new ArgumentException("The client IP header name \"" + name + "\" is not a valid HTTP header name.", nameof(headerName));
                }
            }
            return name;
        }

        /// <summary>
        /// The header a read should use: the one set on the section's options when it names one, otherwise the
        /// process-wide <see cref="Current"/>.
        /// </summary>
        /// <param name="sectionHeader"><see cref="ClientIpOptions.ClientIpHeader"/> of the section being read, or null.</param>
        /// <returns>The header name, or null when client IP headers are not in use (forwarded headers behave as before).</returns>
        public static string? Effective(string? sectionHeader)
        {
            return string.IsNullOrWhiteSpace(sectionHeader) ? Current : sectionHeader.Trim();
        }

        /// <summary>Clears the setting (tests).</summary>
        internal static void Reset()
        {
            Volatile.Write(ref _current, null);
        }
    }
}
