// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Resilience
{
    /// <summary>
    /// No jitter: returns the computed delay unchanged.
    /// </summary>
    public sealed class NoJitter : IJitter
    {
        /// <summary>
        /// Returns the computed delay unchanged.
        /// </summary>
        /// <param name="delay">The computed retry delay. Must not be negative.</param>
        /// <returns>The same value as <paramref name="delay"/>.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="delay"/> is negative.</exception>
        public TimeSpan Apply(TimeSpan delay)
        {
            if (delay < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(delay),
                    "The delay must not be negative, but it is " + delay + ".");
            }

            return delay;
        }
    }
}
