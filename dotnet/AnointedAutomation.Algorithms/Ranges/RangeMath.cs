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
            "clamp 12 0 10 => 10",
            "range-clamping",
            "ISO/IEC 14882:2020, section 24.2.3 (std::clamp).",
            "Requires max >= min; NaN comparisons follow the underlying language rules.",
            Evidence.Proven,
            "volume limiter")]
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
            "is-in-range 5 1 10 => true",
            "range-clamping",
            "ISO/IEC 14882:2020, section 24.2.3 (std::clamp).",
            "Inclusive bounds; requires max >= min.",
            Evidence.Proven,
            "range check")]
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
            "snap 1.23 0.05 => 1.25",
            "grid-snapping",
            "IEEE Std 754-2019, section 5.3 (rounding).",
            "Requires step > 0; midpoint uses AwayFromZero; binary floating point is not exact.",
            Evidence.Approximation,
            "price rounding")]
        public static double Snap(double value, double step)
        {
            InputGuard.NotNaN(value, nameof(value));
            InputGuard.NotNaN(step, nameof(step));
            InputGuard.PositiveStep(step, nameof(step));

            return Math.Round(value / step, MidpointRounding.AwayFromZero) * step;
        }
    }
}
