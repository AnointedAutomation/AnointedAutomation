// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;

namespace AnointedAutomation.APIMiddleware.Security
{
    /// <summary>
    /// How to find the real client IP behind proxies. Forwarded headers are honored only when the direct peer
    /// is a trusted proxy; with nothing configured they are never honored. <see cref="ClientIpHeader"/> is the
    /// alternative for a host whose edge overwrites one header with the real client address.
    /// </summary>
    public class ClientIpOptions
    {
        /// <summary>
        /// Gets or sets the name of a request header that the host's edge overwrites on every request with the real
        /// client address (for example "X-Real-IP"). When set, it is the client IP for this section:
        /// mapped IPv4 is normalized, brackets and ports are stripped, <c>X-Forwarded-For</c> and
        /// <c>CF-Connecting-IP</c> are never used and the trusted proxy settings are not consulted. A missing or malformed
        /// header logs a throttled Warning and the socket peer is used. Null (the default) keeps the behavior above.
        /// For the blacklist and the invalid endpoint tracker to see the same address, name the header once for the
        /// whole process with <see cref="ClientIpExtensions.AddClientIpHeader"/>; a section value overrides it for this
        /// section only. Only set it when every request reaches the service through that edge.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? ClientIpHeader { get; set; }

        /// <summary>Gets or sets whether CF-Connecting-IP is used before X-Forwarded-For. It is believed only when the direct peer is both a trusted proxy and a Cloudflare edge address.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool HonorCfConnectingIp { get; set; }

        /// <summary>Gets or sets proxy addresses or CIDR ranges whose forwarded headers are trusted.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public List<string> TrustedProxies { get; set; } = new List<string>();

        /// <summary>Gets or sets preset names (for example "Cloudflare") whose shipped ranges count as trusted proxies.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public List<string> TrustedProxyProviders { get; set; } = new List<string>();

        /// <summary>
        /// Builds the trusted proxy list.
        /// </summary>
        /// <returns>The list.</returns>
        /// <exception cref="FormatException">Thrown for an invalid entry.</exception>
        /// <exception cref="ArgumentException">Thrown for an unknown preset name.</exception>
        public IpNetworkList BuildTrustedProxies()
        {
            List<string> entries = new List<string>();
            if (TrustedProxies != null)
            {
                entries.AddRange(TrustedProxies);
            }
            if (TrustedProxyProviders != null)
            {
                foreach (string provider in TrustedProxyProviders)
                {
                    entries.AddRange(IpProviderPresets.GetShippedRanges(provider));
                }
            }
            return IpNetworkList.Parse(entries);
        }

        /// <summary>
        /// Throws when the options cannot work: an unusable trusted proxy entry, preset name or header name.
        /// </summary>
        /// <exception cref="FormatException">Thrown for an invalid proxy entry.</exception>
        /// <exception cref="ArgumentException">Thrown for an unknown preset name or an invalid header name.</exception>
        public void Validate()
        {
            if (ClientIpHeader != null)
            {
                ClientIpHeaderSetting.Normalize(ClientIpHeader);
            }
            BuildTrustedProxies();
        }
    }
}
