// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from Stride via the Anointed fork (https://github.com/AnointedAutomation/stride), MIT License, Copyright (c) .NET Foundation and Contributors, Stride contributors, Silicon Studio Corp.

using System;

namespace AnointedAutomation.Algorithms.Interpolation
{
    /// <summary>
    /// Interpolation: a straight blend between two numbers, the fraction a value takes in a range, the two smooth eases,
    /// exponential decay, and the value a curve of knots takes. Learn the shapes once, then recognize them in progress
    /// bars, animation, smoothing, tiered pricing and curves over cost or size.
    /// </summary>
    public static class InterpolationMath
    {

        /// <summary>
        /// Moves from one value toward another by exponential decay, as the fork's
        /// <c>MathUtil.ExpDecay(double, double, double, double)</c> does. The same steps always cover the same fraction of
        /// the remaining distance, so the result does not depend on how large a step is taken.
        /// </summary>
        /// <param name="from">The value at the start of the step.</param>
        /// <param name="to">The value the result moves toward.</param>
        /// <param name="rate">How fast the value closes in; zero keeps the value where it is.</param>
        /// <param name="step">The length of the step.</param>
        /// <returns>The value after one step, between <paramref name="from"/> and <paramref name="to"/>.</returns>
        /// <exception cref="ArgumentOutOfRangeException">An argument is NaN.</exception>
        /// <example>One unit of decay from 0 toward 10 at a rate of 1: <c>ExpDecay(0, 10, 1, 1)</c> returns 6.321205588285577.</example>
        [Algorithm(
            "exp-decay",
            "Move toward a target at a steady rate that is independent of frame or step size: smoothing, cooling, catching up.",
            "from (double), to (double), rate (double), step (double)",
            "double between from and to",
            "exp-decay 0 10 1 1 => 6.321205588285577")]
        public static double ExpDecay(double from, double to, double rate, double step)
        {
            InputGuard.NotNaN(from, nameof(from));
            InputGuard.NotNaN(to, nameof(to));
            InputGuard.NotNaN(rate, nameof(rate));
            InputGuard.NotNaN(step, nameof(step));

            return to + ((from - to) * Math.Exp(-rate * step));
        }

        /// <summary>
        /// Finds where a value sits between two others as a fraction, as the fork's
        /// <c>MathUtil.InverseLerp(double, double, double)</c> does, except that a range without width is refused instead
        /// of answered with NaN.
        /// </summary>
        /// <param name="min">The value at a fraction of zero.</param>
        /// <param name="max">The value at a fraction of one. Must be greater than <paramref name="min"/>.</param>
        /// <param name="value">The value to place; a value outside the range gives a fraction outside [0, 1].</param>
        /// <returns>The fraction, which is 0 at <paramref name="min"/> and 1 at <paramref name="max"/>.</returns>
        /// <exception cref="ArgumentOutOfRangeException">An argument is NaN.</exception>
        /// <exception cref="ArgumentException"><paramref name="max"/> is not greater than <paramref name="min"/>.</exception>
        /// <example>A quarter of the way from 0 to 10: <c>InverseLerp(0, 10, 2.5)</c> returns 0.25.</example>
        [Algorithm(
            "inverse-lerp",
            "Where a value sits between two others as a fraction: percent complete, position in a range.",
            "min (double), max (double > min), value (double)",
            "double, 0 at min and 1 at max",
            "inverse-lerp 0 10 2.5 => 0.25")]
        public static double InverseLerp(double min, double max, double value)
        {
            InputGuard.NotNaN(min, nameof(min));
            InputGuard.NotNaN(max, nameof(max));
            InputGuard.NotNaN(value, nameof(value));
            InputGuard.Increasing(min, max, nameof(max));

            return (value - min) / (max - min);
        }
        /// <summary>
        /// Blends between two values by a fraction, as the fork's <c>MathUtil.Lerp(double, double, double)</c> does.
        /// </summary>
        /// <param name="from">The value at a fraction of zero.</param>
        /// <param name="to">The value at a fraction of one.</param>
        /// <param name="amount">The fraction; a value outside [0, 1] extrapolates.</param>
        /// <returns>The blended value.</returns>
        /// <exception cref="ArgumentOutOfRangeException">An argument is NaN.</exception>
        /// <example>A quarter of the way from 0 to 10: <c>Lerp(0, 10, 0.25)</c> returns 2.5.</example>
        [Algorithm(
            "lerp",
            "Blend between two values by a fraction: progress bars, animation, price between two tiers.",
            "from (double), to (double), amount (double)",
            "double",
            "lerp 0 10 0.25 => 2.5")]
        public static double Lerp(double from, double to, double amount)
        {
            InputGuard.NotNaN(from, nameof(from));
            InputGuard.NotNaN(to, nameof(to));
            InputGuard.NotNaN(amount, nameof(amount));

            return ((1 - amount) * from) + (amount * to);
        }

        /// <summary>
        /// Answers the value of a curve written as knots, the way a price over a quantity or a cost over a size is
        /// usually written down: a straight line between neighboring knots, and the nearest end knot's value outside
        /// them.
        /// </summary>
        /// <param name="knotX">The x of each knot, strictly ascending.</param>
        /// <param name="knotY">The y of each knot, the same length as <paramref name="knotX"/>.</param>
        /// <param name="x">The value to answer for.</param>
        /// <returns>The first knot's y below the first knot and the last knot's y above the last; between two knots,
        /// the straight line through them.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="knotX"/> or <paramref name="knotY"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="x"/> or a knot value is NaN.</exception>
        /// <exception cref="ArgumentException">The knot arrays have different lengths, hold fewer than one knot, or
        /// <paramref name="knotX"/> is not strictly ascending.</exception>
        /// <example>A curve through (50, 5), (100, 8) and (1000, 70):
        /// <c>PiecewiseLinear(new double[] { 50, 100, 1000 }, new double[] { 5, 8, 70 }, 75)</c> returns 6.5.</example>
        [Algorithm(
            "piecewise-linear",
            "A value given by knots and flat outside them: a curve over cost or size, tiered pricing, breakpoints.",
            "knotX (double[] strictly ascending), knotY (double[] same length), x (double)",
            "double; knotY[0] below the first knot, knotY[last] above the last, a straight line between",
            "piecewise-linear [50,100,1000] [5,8,70] 75 => 6.5",
            inProcessOnly = true)]
        public static double PiecewiseLinear(double[] knotX, double[] knotY, double x)
        {
            ValidateKnots(knotX, knotY);
            InputGuard.NotNaN(x, nameof(x));

            int last = knotX.Length - 1;
            if (x <= knotX[0])
            {
                return knotY[0];
            }

            if (x >= knotX[last])
            {
                return knotY[last];
            }

            int segment = FindSegment(knotX, x);
            double fraction = (x - knotX[segment]) / (knotX[segment + 1] - knotX[segment]);
            return Lerp(knotY[segment], knotY[segment + 1], fraction);
        }

        /// <summary>
        /// Eases in and out between 0 and 1 with zero first and second derivatives at both ends, as the fork's
        /// <c>MathUtil.SmootherStep(float)</c> does.
        /// </summary>
        /// <param name="amount">The fraction of the transition; values at or beyond the ends give exactly 0 or 1.</param>
        /// <returns>The eased value, in [0, 1].</returns>
        /// <exception cref="ArgumentOutOfRangeException">The amount is NaN.</exception>
        /// <example>Halfway through the transition: <c>SmootherStep(0.5)</c> returns 0.5.</example>
        [Algorithm(
            "smoother-step",
            "Ease in and out with zero acceleration at the ends: very smooth transitions.",
            "amount (double)",
            "double in [0, 1]",
            "smoother-step 0.5 => 0.5")]
        public static double SmootherStep(double amount)
        {
            InputGuard.NotNaN(amount, nameof(amount));
            if (amount <= 0)
            {
                return 0;
            }

            if (amount >= 1)
            {
                return 1;
            }

            return amount * amount * amount * ((amount * ((amount * 6) - 15)) + 10);
        }

        /// <summary>
        /// Eases in and out between 0 and 1 with a cubic curve, as the fork's <c>MathUtil.SmoothStep(float)</c> does.
        /// </summary>
        /// <param name="amount">The fraction of the transition; values at or beyond the ends give exactly 0 or 1.</param>
        /// <returns>The eased value, in [0, 1].</returns>
        /// <exception cref="ArgumentOutOfRangeException">The amount is NaN.</exception>
        /// <example>Halfway through the transition: <c>SmoothStep(0.5)</c> returns 0.5.</example>
        [Algorithm(
            "smooth-step",
            "Ease in and out between 0 and 1: smooth transitions, fades.",
            "amount (double)",
            "double in [0, 1]",
            "smooth-step 0.5 => 0.5")]
        public static double SmoothStep(double amount)
        {
            InputGuard.NotNaN(amount, nameof(amount));
            if (amount <= 0)
            {
                return 0;
            }

            if (amount >= 1)
            {
                return 1;
            }

            return amount * amount * (3 - (2 * amount));
        }

        private static int FindSegment(double[] knotX, double x)
        {
            int low = 0;
            int high = knotX.Length;
            while (low < high)
            {
                int middle = low + ((high - low) / 2);
                if (x < knotX[middle])
                {
                    high = middle;
                }
                else
                {
                    low = middle + 1;
                }
            }

            return low - 1;
        }

        private static void ValidateKnots(double[] knotX, double[] knotY)
        {
            if (knotX == null)
            {
                throw new ArgumentNullException(nameof(knotX));
            }

            if (knotY == null)
            {
                throw new ArgumentNullException(nameof(knotY));
            }

            if (knotX.Length != knotY.Length)
            {
                throw new ArgumentException(
                    "The knot arrays must be the same length, but knotX has " + knotX.Length
                    + " values and knotY has " + knotY.Length + " values.",
                    nameof(knotY));
            }

            if (knotX.Length < 1)
            {
                throw new ArgumentException(
                    "The curve needs at least one knot, but no knot was given.",
                    nameof(knotX));
            }

            for (int i = 0; i < knotX.Length; i++)
            {
                InputGuard.NotNaN(knotX[i], nameof(knotX));
                InputGuard.NotNaN(knotY[i], nameof(knotY));
            }

            for (int i = 1; i < knotX.Length; i++)
            {
                if (!(knotX[i - 1] < knotX[i]))
                {
                    throw new ArgumentException(
                        "The knot x values must be strictly ascending, but the knot at " + i + " is " + knotX[i]
                        + " after " + knotX[i - 1] + ".",
                        nameof(knotX));
                }
            }
        }
    }
}
