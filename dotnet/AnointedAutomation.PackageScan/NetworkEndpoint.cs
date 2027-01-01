// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.PackageScan
{
    /// <summary>A destination a package names, where it was found and how sure the scan is of it.</summary>
    public sealed class NetworkEndpoint
    {
        /// <summary>Creates an endpoint.</summary>
        /// <param name="kind">How sure the scan is that this is the destination the package names.</param>
        /// <param name="host">The host name or IP address the package names.</param>
        /// <param name="filePath">The file the endpoint was found in.</param>
        /// <param name="line">The one-based line the endpoint was found on, or <see langword="null"/> when it is not known.</param>
        /// <exception cref="ArgumentException"><paramref name="host"/> or <paramref name="filePath"/> is empty.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="line"/> is zero or negative.</exception>
        public NetworkEndpoint(EndpointKind kind, string host, string filePath, int? line)
        {
            if (string.IsNullOrEmpty(host))
            {
                throw new ArgumentException("A network endpoint needs a non-empty host.", nameof(host));
            }

            if (string.IsNullOrEmpty(filePath))
            {
                throw new ArgumentException("A network endpoint needs the non-empty file it was found in.", nameof(filePath));
            }

            if (line.HasValue && line.Value < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(line), "A line number must be at least 1.");
            }

            Kind = kind;
            Host = host;
            FilePath = filePath;
            Line = line;
        }

        /// <summary>The file the endpoint was found in.</summary>
        public string FilePath { get; }

        /// <summary>The host name or IP address the package names.</summary>
        public string Host { get; }

        /// <summary>How sure the scan is that this is the destination the package names.</summary>
        public EndpointKind Kind { get; }

        /// <summary>The one-based line the endpoint was found on, or <see langword="null"/> when it is not known.</summary>
        public int? Line { get; }
    }
}
