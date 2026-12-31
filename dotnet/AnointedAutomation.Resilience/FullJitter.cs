// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Resilience
{
    /// <summary>
    /// Full jitter: returns a uniform random wait in [0, delay], which spreads retries of many callers out in time.
    /// </summary>
    public sealed class FullJitter : IJitter
    {
        private readonly Random random;

        /// <summary>
        /// Creates a full jitter source from the caller's random number generator.
        /// </summary>
        /// <param name="random">The random number generator to draw from. Must not be null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="random"/> is null.</exception>
        public FullJitter(Random random)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random), "The random number generator must not be null.");
            }

            this.random = random;
        }

        /// <summary>
        /// Returns a uniform random wait in [0, delay].
        /// </summary>
        /// <param name="delay">The computed retry delay. Must not be negative.</param>
        /// <returns>A wait in [0, <paramref name="delay"/>].</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="delay"/> is negative.</exception>
        public TimeSpan Apply(TimeSpan delay)
        {
            if (delay < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(delay),
                    "The delay must not be negative, but it is " + delay + ".");
            }

            long maxTicks = delay.Ticks;
            if (maxTicks == 0)
            {
                return TimeSpan.Zero;
            }

            long ticks;
            if (maxTicks == long.MaxValue)
            {
                ticks = this.random.NextInt64();
            }
            else
            {
                ticks = this.random.NextInt64(0, maxTicks + 1);
            }

            return TimeSpan.FromTicks(ticks);
        }
    }
}
