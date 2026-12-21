// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.SEO.Crawling
{
    /// <summary>
    /// What one <see cref="GuardedFetcher"/> run may do: how many bytes one answer may carry, how many redirects are
    /// followed, how long one request may take, and whether non-public hosts are allowed. Every value is required and
    /// checked, so no unset option silently becomes a permissive default.
    /// </summary>
    public sealed class GuardedFetchOptions
    {
        /// <summary>Creates the options.</summary>
        /// <param name="maxBytes">The most bytes one answer may carry; a longer body is cut at the cap and flagged.</param>
        /// <param name="maxRedirects">How many redirects one request may follow.</param>
        /// <param name="timeout">How long one request may take before it is cut.</param>
        /// <param name="userAgent">The User-Agent every request sends. A blank value is refused.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxBytes"/> is not positive, <paramref name="maxRedirects"/> is negative, or <paramref name="timeout"/> is not positive.</exception>
        /// <exception cref="ArgumentException"><paramref name="userAgent"/> is null, empty or white space.</exception>
        public GuardedFetchOptions(int maxBytes, int maxRedirects, TimeSpan timeout, string userAgent)
        {
            if (maxBytes <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxBytes), "maxBytes must be positive.");
            }
            if (maxRedirects < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxRedirects), "maxRedirects must be zero or more.");
            }
            if (timeout <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(timeout), "timeout must be positive.");
            }
            if (string.IsNullOrWhiteSpace(userAgent))
            {
                throw new ArgumentException("userAgent must name the caller.", nameof(userAgent));
            }
            this.maxBytes = maxBytes;
            this.maxRedirects = maxRedirects;
            this.timeout = timeout;
            UserAgent = userAgent;
        }

        /// <summary>
        /// When true, loopback and private network targets are fetched. Off by default, so a URL from an untrusted
        /// source cannot make the caller read the local network or a cloud metadata service.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool allowPrivateHosts { get; set; }

        /// <summary>
        /// The handler every request goes through. It must not follow redirects itself, because the fetcher follows
        /// each one and re-checks the target; the default handler does not. When null, the fetcher creates and disposes
        /// its own handler, which also resolves once in a connect callback, refuses a non-public answer there and
        /// connects to the address it validated. A supplied handler owns that connect-time guard.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public HttpMessageHandler? Handler { get; set; }

        /// <summary>The most bytes one answer may carry. The default of the owning <see cref="GuardedFetcher"/>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int maxBytes { get; }

        /// <summary>How many redirects one request may follow.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int maxRedirects { get; }

        /// <summary>Resolves a host name for the host guard. Defaults to the system resolver; tests replace it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public Func<string, CancellationToken, Task<IReadOnlyList<IPAddress>>>? ResolveHost { get; set; }

        /// <summary>How long one request may take before it is cut.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public TimeSpan timeout { get; }

        /// <summary>The User-Agent every request sends.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string UserAgent { get; }
    }
}
