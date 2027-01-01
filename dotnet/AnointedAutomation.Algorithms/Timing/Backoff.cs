// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️


using System;

namespace AnointedAutomation.Algorithms.Timing
{
    /// <summary>
    /// Wait times that grow after every failed try and stop at a ceiling: webhook retries, API retries, reconnects and
    /// anything else that must back off without waiting forever.
    /// </summary>
    public static class Backoff
    {
        /// <summary>
        /// Returns the wait before try <paramref name="attempt"/> failed again: the base doubled once per try and
        /// capped at the ceiling, with no jitter (a caller that wants jitter adds it to the result).
        /// </summary>
        /// <param name="baseTicks">The wait before the second try, in ticks. Must be greater than zero.</param>
        /// <param name="maxTicks">The ceiling, in ticks. Must not be below <paramref name="baseTicks"/>.</param>
        /// <param name="attempt">The one-based number of the try that just failed. Must be at least 1.</param>
        /// <returns>The wait in ticks, in [<paramref name="baseTicks"/>, <paramref name="maxTicks"/>].</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="baseTicks"/> is zero or less, or
        /// <paramref name="attempt"/> is less than 1.</exception>
        /// <exception cref="ArgumentException"><paramref name="maxTicks"/> is below <paramref name="baseTicks"/>.</exception>
        /// <example>Four tries at a base of 10 ticks and a ceiling of 100: <c>CappedExponentialTicks(10, 100, 4)</c>
        /// returns 80, and the fifth try returns the ceiling of 100.</example>
        [Algorithm(
            "capped-exponential-backoff",
            "Wait longer after each failed try, up to a ceiling: webhook retries, API retries, reconnects.",
            "baseTicks (long > 0), maxTicks (long >= baseTicks), attempt (int >= 1)",
            "long ticks in [baseTicks, maxTicks]",
            "capped-exponential-backoff 10 100 4 => 80",
            "exponential-backoff",
            "Wikipedia, Exponential backoff.",
            "Design rule; ignores queue length and system load; attempt starts at 1.",
            Evidence.DesignTool,
            "API retry")]
        public static long CappedExponentialTicks(long baseTicks, long maxTicks, int attempt)
        {
            if (baseTicks <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(baseTicks),
                    "The base must be greater than zero ticks, but it is " + baseTicks + ".");
            }

            if (maxTicks < baseTicks)
            {
                throw new ArgumentException(
                    "The ceiling must not be below the base, but the range is [" + baseTicks + ", " + maxTicks + "].",
                    nameof(maxTicks));
            }

            if (attempt < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(attempt),
                    "The attempt is one-based, so it must be at least 1, but it is " + attempt + ".");
            }

            int doublings = attempt - 1;

            // 62 doublings already cover long.MaxValue for any base of at least one tick, and a shift of 62 or more
            // would wrap instead of growing, so the ceiling is the answer. Otherwise the guard below proves the shifted
            // product fits: baseTicks <= maxTicks >> doublings means baseTicks * 2^doublings <= maxTicks.
            if (doublings >= 62 || baseTicks > maxTicks >> doublings)
            {
                return maxTicks;
            }

            long grown = baseTicks << doublings;
            return grown > maxTicks ? maxTicks : grown;
        }
    }
}
