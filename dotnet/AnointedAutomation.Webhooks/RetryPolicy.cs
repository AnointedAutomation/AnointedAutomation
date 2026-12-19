// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Webhooks
{
    /// <summary>
    /// How long to wait between tries and when to stop trying: a bounded number of attempts, a first delay and a
    /// ceiling for every delay after it. The policy answers for one delivery; the caller owns the queue and the clock.
    /// </summary>
    public sealed class RetryPolicy
    {
        /// <summary>
        /// Creates a retry policy and checks that it describes a schedule a caller could actually run.
        /// </summary>
        /// <param name="maxAttempts">How many tries are allowed in total, including the first one. At least 1.</param>
        /// <param name="baseDelay">The wait after the first failed try. Greater than zero.</param>
        /// <param name="maxDelay">The ceiling for every wait. Not below <paramref name="baseDelay"/>.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxAttempts"/> is less than 1 or
        /// <paramref name="baseDelay"/> is zero or less.</exception>
        /// <exception cref="ArgumentException"><paramref name="maxDelay"/> is below
        /// <paramref name="baseDelay"/>.</exception>
        public RetryPolicy(int maxAttempts, TimeSpan baseDelay, TimeSpan maxDelay)
        {
            if (maxAttempts < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxAttempts),
                    "A policy needs at least one attempt, but it allows " + maxAttempts + ".");
            }

            if (baseDelay <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(baseDelay),
                    "The base delay must be greater than zero, but it is " + baseDelay + ".");
            }

            if (maxDelay < baseDelay)
            {
                throw new ArgumentException(
                    "The maximum delay must not be below the base delay, but the range is [" + baseDelay + ", "
                        + maxDelay + "].",
                    nameof(maxDelay));
            }

            MaxAttempts = maxAttempts;
            BaseDelay = baseDelay;
            MaxDelay = maxDelay;
        }

        /// <summary>Gets how many tries are allowed in total, including the first one.</summary>
        public int MaxAttempts { get; }

        /// <summary>Gets the wait after the first failed try.</summary>
        public TimeSpan BaseDelay { get; }

        /// <summary>Gets the ceiling for every wait.</summary>
        public TimeSpan MaxDelay { get; }
    }
}
