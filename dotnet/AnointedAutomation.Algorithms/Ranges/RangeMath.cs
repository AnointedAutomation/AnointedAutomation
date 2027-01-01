// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from Stride via the Anointed fork (https://github.com/AnointedAutomation/stride), MIT License, Copyright (c) .NET Foundation and Contributors, Stride contributors, Silicon Studio Corp.

using System;

namespace AnointedAutomation.Algorithms.Ranges
{
    /// <summary>
    /// Keeping a number inside limits and placing it on a grid: min and max prices, volume, health bars, and rounding to
    /// a step such as five cents or fifteen minutes.
    /// </summary>
    public static class RangeMath
    {
        /// <summary>
        /// Keeps a value between two limits, as the fork's <c>MathUtil.Clamp(double, double, double)</c> does.
        /// </summary>
        /// <param name="value">The value to keep.</param>
        /// <param name="min">The lower limit.</param>
        /// <param name="max">The upper limit. Must not be below <paramref name="min"/>.</param>
        /// <returns>The value, or the limit it passed.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The value is NaN.</exception>
        /// <exception cref="ArgumentException"><paramref name="max"/> is below <paramref name="min"/>.</exception>
        /// <example>A value above the ceiling: <c>Clamp(12, 0, 10)</c> returns 10.</example>
        [Algorithm(
            "clamp",
            "Keep a value inside limits: min/max prices, volume, health bars.",
            "value (double), min (double), max (double >= min)",
            "double in [min, max]",
            "clamp 12 0 10 => 10")]
        public static double Clamp(double value, double min, double max)
        {
            InputGuard.NotNaN(value, nameof(value));
            InputGuard.NotNaN(min, nameof(min));
            InputGuard.NotNaN(max, nameof(max));
            if (max < min)
            {
                throw new ArgumentException(
                    "The maximum must not be below the minimum, but the range is [" + min + ", " + max + "].",
                    nameof(max));
            }

            return Math.Clamp(value, min, max);
        }

        /// <summary>
        /// Tells whether a value is inside two limits, both included, as the fork's
        /// <c>MathUtil.IsInRange(int, int, int)</c> does.
        /// </summary>
        /// <param name="value">The value to check.</param>
        /// <param name="min">The lower limit, included.</param>
        /// <param name="max">The upper limit, included. Must not be below <paramref name="min"/>.</param>
        /// <returns>True when <paramref name="min"/> &lt;= <paramref name="value"/> &lt;= <paramref name="max"/>.</returns>
        /// <exception cref="ArgumentException"><paramref name="max"/> is below <paramref name="min"/>.</exception>
        /// <example>Five inside one to ten: <c>IsInRange(5, 1, 10)</c> returns true.</example>
        [Algorithm(
            "is-in-range",
            "Check whether a value is within inclusive bounds.",
            "value (int), min (int), max (int >= min)",
            "bool",
            "is-in-range 5 1 10 => true")]
        public static bool IsInRange(int value, int min, int max)
        {
            if (max < min)
            {
                throw new ArgumentException(
                    "The maximum must not be below the minimum, but the range is [" + min + ", " + max + "].",
                    nameof(max));
            }

            return min <= value && value <= max;
        }

        /// <summary>
        /// Rounds a value to the nearest multiple of a step, as the fork's <c>MathUtil.Snap(double, double)</c> does,
        /// except that a step of zero or less is refused instead of returning the value unchanged.
        /// </summary>
        /// <param name="value">The value to snap.</param>
        /// <param name="step">The step to snap to. Must be greater than zero.</param>
        /// <returns>The nearest multiple of <paramref name="step"/>; a halfway value goes away from zero.</returns>
        /// <exception cref="ArgumentOutOfRangeException">An argument is NaN, or the step is zero, negative or infinite.</exception>
        /// <example>A price rounded to five cents: <c>Snap(1.23, 0.05)</c> returns 1.25.</example>
        [Algorithm(
            "snap",
            "Round to the nearest step: grid snapping, price rounding to .05, time slots.",
            "value (double), step (double > 0)",
            "double, a multiple of step",
            "snap 1.23 0.05 => 1.25")]
        public static double Snap(double value, double step)
        {
            InputGuard.NotNaN(value, nameof(value));
            InputGuard.NotNaN(step, nameof(step));
            InputGuard.PositiveStep(step, nameof(step));

            return Math.Round(value / step, MidpointRounding.AwayFromZero) * step;
        }

        /// <summary>
        /// Finds which band a value falls in among ascending upper bounds: the index of the first bound that reaches the
        /// value, or the number of bounds when none does. Tiered pricing, size bands and grade cutoffs.
        /// </summary>
        /// <param name="ascendingBounds">The upper bound of each band, strictly ascending.</param>
        /// <param name="x">The value to place.</param>
        /// <param name="upperInclusive">True when a value on a bound belongs to the band that bound ends; false when it
        /// belongs to the next band.</param>
        /// <returns>The index of the first bound that reaches <paramref name="x"/>, or
        /// <paramref name="ascendingBounds"/>'s length when none does.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="ascendingBounds"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="x"/> or a bound is NaN.</exception>
        /// <exception cref="ArgumentException"><paramref name="ascendingBounds"/> is not strictly ascending.</exception>
        /// <example>With bands ending at 250 and 1000: <c>StepIndex(new double[] { 250, 1000 }, 251, true)</c> returns
        /// 1.</example>
        [Algorithm(
            "step-index",
            "Find the first tier or band a value falls in from ascending thresholds: tiered pricing, size bands, grades.",
            "ascendingBounds (double[] strictly ascending), x (double), upperInclusive (bool)",
            "int; the index of the first bound reaching x, or ascendingBounds.Length when none does",
            "step-index [250,1000] 251 true => 1",
            inProcessOnly = true)]
        public static int StepIndex(double[] ascendingBounds, double x, bool upperInclusive)
        {
            if (ascendingBounds == null)
            {
                throw new ArgumentNullException(nameof(ascendingBounds));
            }

            InputGuard.NotNaN(x, nameof(x));
            ValidateBounds(ascendingBounds);

            int low = 0;
            int high = ascendingBounds.Length;
            while (low < high)
            {
                int middle = low + ((high - low) / 2);
                bool reached = upperInclusive ? x <= ascendingBounds[middle] : x < ascendingBounds[middle];
                if (reached)
                {
                    high = middle;
                }
                else
                {
                    low = middle + 1;
                }
            }

            return low;
        }

        private static void ValidateBounds(double[] ascendingBounds)
        {
            for (int i = 0; i < ascendingBounds.Length; i++)
            {
                InputGuard.NotNaN(ascendingBounds[i], nameof(ascendingBounds));
            }

            for (int i = 1; i < ascendingBounds.Length; i++)
            {
                if (!(ascendingBounds[i - 1] < ascendingBounds[i]))
                {
                    throw new ArgumentException(
                        "The bounds must be strictly ascending, but the bound at " + i + " is " + ascendingBounds[i]
                        + " after " + ascendingBounds[i - 1] + ".",
                        nameof(ascendingBounds));
                }
            }
        }
    }
}
