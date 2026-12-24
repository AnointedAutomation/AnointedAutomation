// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Caching
{
    /// <summary>
    /// Expiration options for a single cache entry. Both values are optional; when both are null the entry lives until
    /// it is evicted or removed. Each value, when set, must be greater than <see cref="TimeSpan.Zero"/>.
    /// </summary>
    public sealed class CacheEntryOptions
    {
        /// <summary>
        /// Creates the options and validates them up front.
        /// </summary>
        /// <param name="absoluteExpirationRelativeToNow">The absolute time-to-live, or null for no absolute expiration.</param>
        /// <param name="slidingExpiration">The sliding time-to-live renewed on every hit, or null for no sliding expiration.</param>
        /// <exception cref="ArgumentOutOfRangeException">A set value is not greater than <see cref="TimeSpan.Zero"/>.</exception>
        public CacheEntryOptions(TimeSpan? absoluteExpirationRelativeToNow, TimeSpan? slidingExpiration)
        {
            if (absoluteExpirationRelativeToNow.HasValue && absoluteExpirationRelativeToNow.Value <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(absoluteExpirationRelativeToNow),
                    absoluteExpirationRelativeToNow.Value,
                    "Absolute expiration must be greater than zero when it is set.");
            }

            if (slidingExpiration.HasValue && slidingExpiration.Value <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(slidingExpiration),
                    slidingExpiration.Value,
                    "Sliding expiration must be greater than zero when it is set.");
            }

            AbsoluteExpirationRelativeToNow = absoluteExpirationRelativeToNow;
            SlidingExpiration = slidingExpiration;
        }

        /// <summary>
        /// Gets the absolute time-to-live, or null when there is no absolute expiration.
        /// </summary>
        public TimeSpan? AbsoluteExpirationRelativeToNow { get; }

        /// <summary>
        /// Gets the sliding time-to-live renewed on every hit, or null when there is no sliding expiration.
        /// </summary>
        public TimeSpan? SlidingExpiration { get; }
    }
}
