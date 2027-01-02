// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Algorithms.Scheduling
{
    /// <summary>
    /// Recurring events on a fixed period from an anchor: billing cycles, cron-like sweeps, weekly releases and any
    /// other schedule that repeats at a fixed length from a fixed start.
    /// </summary>
    public static class Periodic
    {
        /// <summary>
        /// Returns the first occurrence strictly greater than <paramref name="after"/>.
        /// </summary>
        /// <param name="after">The exclusive lower bound, in caller-chosen ticks.</param>
        /// <param name="anchor">The anchor instant, in caller-chosen ticks.</param>
        /// <param name="period">The period length, in caller-chosen ticks. Must be greater than zero.</param>
        /// <returns>The smallest occurrence greater than <paramref name="after"/>.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="period"/> is zero or negative.</exception>
        /// <exception cref="OverflowException">The arithmetic overflows.</exception>
        /// <example>Four periods of 10 ticks from anchor 0: after 25 the next occurrence is 30, and after 30 it is 40.</example>
        [Algorithm(
            "next-occurrence",
            "Finding the next occurrence of a fixed cadence after an instant: billing cycles, cron-like sweeps, weekly releases.",
            "after (long), anchor (long), period (long > 0)",
            "long instant strictly greater than after",
            "next-occurrence 25 0 10 => 30")]
        public static long NextOccurrence(long after, long anchor, long period)
        {
            InputGuard.PositiveLong(period, nameof(period));

            checked
            {
                return anchor + (PeriodIndex(after, anchor, period) + 1) * period;
            }
        }

        /// <summary>
        /// Returns the zero-based index of the period that contains <paramref name="instant"/>.
        /// </summary>
        /// <param name="instant">The instant, in caller-chosen ticks.</param>
        /// <param name="anchor">The anchor instant, in caller-chosen ticks.</param>
        /// <param name="period">The period length, in caller-chosen ticks. Must be greater than zero.</param>
        /// <returns>The floor of (instant - anchor) / period, rounding toward minus infinity.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="period"/> is zero or negative.</exception>
        /// <exception cref="OverflowException">The arithmetic overflows.</exception>
        /// <example>Anchor 0 with periods of 10 ticks: instant 25 is in period 2 and instant -1 is in period -1.</example>
        [Algorithm(
            "period-index",
            "Assigning an instant to a zero-based period on a fixed cadence: billing cycles, cron-like sweeps, weekly releases.",
            "instant (long), anchor (long), period (long > 0)",
            "long index, possibly negative",
            "period-index 25 0 10 => 2")]
        public static long PeriodIndex(long instant, long anchor, long period)
        {
            InputGuard.PositiveLong(period, nameof(period));

            checked
            {
                long delta = instant - anchor;
                long quotient = delta / period;
                long remainder = delta % period;
                if (remainder < 0)
                {
                    quotient -= 1;
                }

                return quotient;
            }
        }
    }
}
