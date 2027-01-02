// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;

namespace AnointedAutomation.APIMiddleware.Security
{

    /// <summary>
    /// Built-in provider presets: the official published ranges shipped with the package (source URL and fetch
    /// date are in <c>IpProviderPresets.Data.cs</c>) and where to refresh them from. Presets only widen what is
    /// matched; keep the shipped lists current by upgrading the package or enabling the scheduled refresh.
    /// </summary>
    public static partial class IpProviderPresets
    {
        /// <summary>The Cloudflare preset name.</summary>
        public const string Cloudflare = "Cloudflare";

        /// <summary>The AWS CloudFront preset name.</summary>
        public const string CloudFront = "CloudFront";

        /// <summary>The Fastly preset name.</summary>
        public const string Fastly = "Fastly";

        private static readonly Dictionary<string, IpProviderSource> Sources = new Dictionary<string, IpProviderSource>(StringComparer.OrdinalIgnoreCase)
        {
            { Cloudflare, new IpProviderSource(Cloudflare, new string[] { ProviderEndpoints.Get("CloudflareV4"), ProviderEndpoints.Get("CloudflareV6") }, IpProviderFormat.LineSeparated) },
            { Fastly, new IpProviderSource(Fastly, new string[] { ProviderEndpoints.Get("Fastly") }, IpProviderFormat.FastlyJson) },
            { CloudFront, new IpProviderSource(CloudFront, new string[] { ProviderEndpoints.Get("CloudFront") }, IpProviderFormat.AwsCloudFrontJson) }
        };

        /// <summary>Gets the names of all presets.</summary>
        public static IReadOnlyList<string> GetNames()
        {
            return new List<string>(Sources.Keys);
        }

        /// <summary>
        /// Gets the ranges shipped with the package for a preset.
        /// </summary>
        /// <param name="name">The preset name (case-insensitive).</param>
        /// <returns>The CIDR strings.</returns>
        /// <exception cref="ArgumentException">Thrown for an unknown preset name.</exception>
        public static IReadOnlyList<string> GetShippedRanges(string name)
        {
            string canonical = GetSource(name).Name;
            if (canonical.Equals(Cloudflare, StringComparison.Ordinal))
            {
                return CloudflareRanges;
            }
            if (canonical.Equals(Fastly, StringComparison.Ordinal))
            {
                return FastlyRanges;
            }
            return CloudFrontRanges;
        }

        /// <summary>
        /// Gets the source description for a preset.
        /// </summary>
        /// <param name="name">The preset name (case-insensitive).</param>
        /// <returns>The source.</returns>
        /// <exception cref="ArgumentException">Thrown for an unknown preset name.</exception>
        public static IpProviderSource GetSource(string name)
        {
            IpProviderSource? source;
            if (name == null || !Sources.TryGetValue(name.Trim(), out source))
            {
                throw new ArgumentException("Unknown IP provider preset '" + name + "'. Known: " + string.Join(", ", Sources.Keys) + ".", nameof(name));
            }
            return source;
        }
    }
}
