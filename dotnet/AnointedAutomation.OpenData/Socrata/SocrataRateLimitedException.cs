// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.OpenData.Socrata
{
    /// <summary>Socrata answered HTTP 429. The library never retries; the caller schedules the next attempt.</summary>
    public sealed class SocrataRateLimitedException : Exception
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="retryAfterSeconds">The Retry-After delay in seconds, or null when the header was absent.</param>
        public SocrataRateLimitedException(int? retryAfterSeconds)
            : base(retryAfterSeconds.HasValue ? $"Socrata rate limited the request; retry after {retryAfterSeconds.Value} seconds." : "Socrata rate limited the request; no Retry-After given.")
        {
            RetryAfterSeconds = retryAfterSeconds;
        }

        /// <summary>The Retry-After delay in seconds, or null when unknown.</summary>
        public int? RetryAfterSeconds { get; }
    }
}
