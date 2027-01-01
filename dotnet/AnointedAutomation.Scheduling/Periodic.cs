// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Scheduling
{
    /// <summary>
    /// Recurring events on a fixed period from an anchor.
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
        public static long NextOccurrence(long after, long anchor, long period)
        {
            if (period <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(period),
                    "The period must be greater than zero, but it is " + period + ".");
            }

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
        public static long PeriodIndex(long instant, long anchor, long period)
        {
            if (period <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(period),
                    "The period must be greater than zero, but it is " + period + ".");
            }

            checked
            {
                long delta = instant - anchor;
                long quotient = delta / period;
                long remainder = delta % period;
                if (remainder != 0 && remainder < 0)
                {
                    quotient -= 1;
                }

                return quotient;
            }
        }
    }
}
