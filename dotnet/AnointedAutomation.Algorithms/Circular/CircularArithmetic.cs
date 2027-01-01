// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️


using System;

namespace AnointedAutomation.Algorithms.Circular
{
    /// <summary>
    /// Modular arithmetic for anything that wraps around: clocks, compass headings, weekdays, months, ring buffers and
    /// rotating schedules. Learn circles once, then recognize them everywhere.
    /// </summary>
    public static class CircularArithmetic
    {
        /// <summary>
        /// Adds a step to a value on a circle of the given size and wraps the result into [0, size).
        /// </summary>
        /// <param name="value">The starting point on the circle.</param>
        /// <param name="step">The amount to move, which may be negative to move backward.</param>
        /// <param name="size">How many positions the circle has. Must be greater than zero.</param>
        /// <returns>The new point, in [0, size).</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="size"/> is zero or negative.</exception>
        /// <example>3 hours after 11 on a 12 hour clock: <c>WrapAdd(11, 3, 12)</c> returns 2.</example>
        [Algorithm(
            "wrap-add",
            "Anything that wraps around: clocks, compass headings, weekdays, months, ring buffers, rotating schedules.",
            "value (long), step (long, may be negative), size (long > 0)",
            "long in [0, size)",
            "wrap-add 11 3 12 => 2",
            "modular-arithmetic",
            "Rosen, K. H. 2011. Discrete Mathematics and Its Applications, 7th ed., section 2.3",
            "Requires size > 0; the result is reduced into [0, size).",
            Evidence.Proven,
            "clock arithmetic")]
        public static long WrapAdd(long value, long step, long size)
        {
            RequireSize(size);

            // Adding two longs can pass the range of a long, so the sum is taken in Int128, which holds any long plus
            // any long exactly. The remainder is then smaller than the size and fits a long again.
            Int128 wrapped = ((Int128)value + step) % size;
            if (wrapped < 0)
            {
                wrapped += size;
            }

            return (long)wrapped;
        }

        /// <summary>
        /// Finds the shortest way between two points on a circle, in either direction.
        /// </summary>
        /// <param name="from">The starting point on the circle.</param>
        /// <param name="to">The other point on the circle.</param>
        /// <param name="size">How many positions the circle has. Must be greater than zero.</param>
        /// <returns>The shortest number of steps, in [0, size / 2].</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="size"/> is zero or negative.</exception>
        /// <example>From 11 to 1 on a 12 hour clock: <c>WrapDistance(11, 1, 12)</c> returns 2.</example>
        [Algorithm(
            "wrap-distance",
            "Shortest way between two points on a circle: hours between clock times, degrees between headings, days between weekdays.",
            "from (long), to (long), size (long > 0)",
            "long in [0, size / 2]",
            "wrap-distance 11 1 12 => 2",
            "modular-arithmetic",
            "Rosen, K. H. 2011. Discrete Mathematics and Its Applications, 7th ed., section 2.3",
            "Requires size > 0; the distance is at most floor(size / 2).",
            Evidence.Proven,
            "clock arithmetic")]
        public static long WrapDistance(long from, long to, long size)
        {
            RequireSize(size);

            long forward = WrapAdd(to, NegativeRemainder(from, size), size);
            return Math.Min(forward, size - forward);
        }

        /// <summary>
        /// Returns the remainder of <c>-value</c> divided by the size, so a walk backward across the start of the circle
        /// can use <see cref="WrapAdd"/> without negating a long that cannot be negated.
        /// </summary>
        /// <param name="value">The point to walk back from.</param>
        /// <param name="size">How many positions the circle has.</param>
        /// <returns>A number in (-size, size) that is congruent to <c>-value</c>.</returns>
        private static long NegativeRemainder(long value, long size)
        {
            // The negation is taken in Int128 because -long.MinValue does not fit a long.
            Int128 negated = -(Int128)value;
            return (long)(negated % size);
        }

        /// <summary>
        /// Checks the size of a circle, because a circle of zero places has no position to answer with.
        /// </summary>
        /// <param name="size">How many positions the circle has.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="size"/> is zero or negative.</exception>
        private static void RequireSize(long size)
        {
            if (size <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(size),
                    "The circle size must be greater than zero, because a circle of no places has no position.");
            }
        }
    }
}
