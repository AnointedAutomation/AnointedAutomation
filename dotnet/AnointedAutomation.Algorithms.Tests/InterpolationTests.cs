// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms.Interpolation;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for the interpolation algorithms: each one gives the value the Stride fork gives for a known input,
    /// holds its ends, and refuses NaN rather than answering with NaN.
    /// </summary>
    public class InterpolationTests
    {

        /// <summary>
        /// Proves that a NaN argument is refused, because decay with no number in it has no answer to give.
        /// </summary>
        [Fact]
        public void ExpDecay_NaN_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => InterpolationMath.ExpDecay(double.NaN, 10, 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => InterpolationMath.ExpDecay(0, 10, double.NaN, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => InterpolationMath.ExpDecay(0, 10, 1, double.NaN));
        }

        /// <summary>
        /// Proves that a step of no length leaves the value where it was, so decay does not move without time.
        /// </summary>
        [Fact]
        public void ExpDecay_NoStep_StaysAtStart()
        {
            Assert.Equal(0.0, InterpolationMath.ExpDecay(0, 10, 1, 0));
        }

        /// <summary>
        /// Proves that one unit of decay from 0 toward 10 at a rate of 1 gives 6.321205588285577, the value the fork's
        /// ExpDecay(double) gives.
        /// </summary>
        [Fact]
        public void ExpDecay_OneStep_MatchesTheFork()
        {
            Assert.Equal(6.321205588285577, InterpolationMath.ExpDecay(0, 10, 1, 1), 12);
        }

        /// <summary>
        /// Proves that the fraction is exactly 0 at the minimum and 1 at the maximum, so a range holds its own ends.
        /// </summary>
        [Fact]
        public void InverseLerp_Endpoints_ReturnZeroAndOne()
        {
            Assert.Equal(0.0, InterpolationMath.InverseLerp(0, 10, 0));
            Assert.Equal(1.0, InterpolationMath.InverseLerp(0, 10, 10));
        }

        /// <summary>
        /// Proves that a range with no width is refused instead of answered with NaN, which the fork returns.
        /// </summary>
        [Fact]
        public void InverseLerp_EqualBounds_Throws()
        {
            Assert.Throws<ArgumentException>(() => InterpolationMath.InverseLerp(5, 5, 5));
        }

        /// <summary>
        /// Proves that a maximum below the minimum is refused, because the fraction would run the other way and no
        /// caller can use it.
        /// </summary>
        [Fact]
        public void InverseLerp_MinAboveMax_Throws()
        {
            Assert.Throws<ArgumentException>(() => InterpolationMath.InverseLerp(10, 0, 5));
        }

        /// <summary>
        /// Proves that a NaN argument is refused, because no fraction can be taken against it.
        /// </summary>
        [Fact]
        public void InverseLerp_NaN_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => InterpolationMath.InverseLerp(double.NaN, 10, 5));
            Assert.Throws<ArgumentOutOfRangeException>(() => InterpolationMath.InverseLerp(0, 10, double.NaN));
        }

        /// <summary>
        /// Proves that 2.5 is a quarter of the way from 0 to 10, the result the fork's InverseLerp(double) gives.
        /// </summary>
        [Fact]
        public void InverseLerp_ValueBetween_ReturnsQuarter()
        {
            Assert.Equal(0.25, InterpolationMath.InverseLerp(0, 10, 2.5));
        }

        /// <summary>
        /// Proves that a fraction of zero returns the start and one returns the end, so a blend holds its endpoints.
        /// </summary>
        [Fact]
        public void Lerp_Endpoints_ReturnStartAndEnd()
        {
            Assert.Equal(3.0, InterpolationMath.Lerp(3, 7, 0));
            Assert.Equal(7.0, InterpolationMath.Lerp(3, 7, 1));
        }

        /// <summary>
        /// Proves that a NaN argument is refused, because a blend with no number in it has no answer to give.
        /// </summary>
        [Fact]
        public void Lerp_NaN_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => InterpolationMath.Lerp(double.NaN, 10, 0.5));
            Assert.Throws<ArgumentOutOfRangeException>(() => InterpolationMath.Lerp(0, double.NaN, 0.5));
            Assert.Throws<ArgumentOutOfRangeException>(() => InterpolationMath.Lerp(0, 10, double.NaN));
        }
        /// <summary>
        /// Proves that a quarter of the way from 0 to 10 is 2.5, the result the fork's Lerp(double) gives.
        /// </summary>
        [Fact]
        public void Lerp_QuarterBetween_ReturnsTwoPointFive()
        {
            Assert.Equal(2.5, InterpolationMath.Lerp(0, 10, 0.25));
        }

        /// <summary>
        /// Proves that a curve through the knots gives the interpolated value between them and holds the end knot's
        /// value outside them.
        /// </summary>
        [Fact]
        public void PiecewiseLinear_Knots_ReturnsExpected()
        {
            double[] knotX = new double[] { 50, 100, 1000 };
            double[] knotY = new double[] { 5, 8, 70 };

            Assert.Equal(6.5, InterpolationMath.PiecewiseLinear(knotX, knotY, 75), 9);
            Assert.Equal(39.0, InterpolationMath.PiecewiseLinear(knotX, knotY, 550), 9);
            Assert.Equal(5.0, InterpolationMath.PiecewiseLinear(knotX, knotY, 10), 9);
            Assert.Equal(70.0, InterpolationMath.PiecewiseLinear(knotX, knotY, 2000), 9);
            Assert.Equal(8.0, InterpolationMath.PiecewiseLinear(knotX, knotY, 100), 9);
        }

        /// <summary>
        /// Proves that knot arrays of different lengths are refused, because each x needs one y.
        /// </summary>
        [Fact]
        public void PiecewiseLinear_LengthMismatch_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => InterpolationMath.PiecewiseLinear(new double[] { 1, 2 }, new double[] { 1 }, 1));
        }

        /// <summary>
        /// Proves that a NaN to answer for or a NaN knot is refused, because no line passes through it.
        /// </summary>
        [Fact]
        public void PiecewiseLinear_NaN_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => InterpolationMath.PiecewiseLinear(new double[] { 1, 2 }, new double[] { 3, 4 }, double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => InterpolationMath.PiecewiseLinear(new double[] { 1, double.NaN }, new double[] { 3, 4 }, 1));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => InterpolationMath.PiecewiseLinear(new double[] { 1, 2 }, new double[] { 3, double.NaN }, 1));
        }

        /// <summary>
        /// Proves that a curve with no knots is refused, because there is no value to answer with.
        /// </summary>
        [Fact]
        public void PiecewiseLinear_NoKnots_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => InterpolationMath.PiecewiseLinear(Array.Empty<double>(), Array.Empty<double>(), 1));
        }

        /// <summary>
        /// Proves that an x that is not strictly above the one before is refused, so a segment is never ambiguous.
        /// </summary>
        [Fact]
        public void PiecewiseLinear_NotAscending_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => InterpolationMath.PiecewiseLinear(new double[] { 1, 1 }, new double[] { 2, 3 }, 1));
            Assert.Throws<ArgumentException>(
                () => InterpolationMath.PiecewiseLinear(new double[] { 2, 1 }, new double[] { 2, 3 }, 1));
        }

        /// <summary>
        /// Proves that a null knot array is refused, because a curve cannot be drawn from no array at all.
        /// </summary>
        [Fact]
        public void PiecewiseLinear_NullKnots_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => InterpolationMath.PiecewiseLinear(null!, new double[] { 1 }, 1));
            Assert.Throws<ArgumentNullException>(
                () => InterpolationMath.PiecewiseLinear(new double[] { 1 }, null!, 1));
        }

        /// <summary>
        /// Proves that the smoother ease is exactly halfway at the halfway point, the result the fork's SmootherStep
        /// gives.
        /// </summary>
        [Fact]
        public void SmootherStep_Half_ReturnsHalf()
        {
            Assert.Equal(0.5, InterpolationMath.SmootherStep(0.5));
        }

        /// <summary>
        /// Proves that a NaN amount is refused, because the smoother ease has no value between its ends for it.
        /// </summary>
        [Fact]
        public void SmootherStep_NaN_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => InterpolationMath.SmootherStep(double.NaN));
        }

        /// <summary>
        /// Proves that the smoother ease holds 0 below the start and 1 above the end, so a transition never overshoots.
        /// </summary>
        [Fact]
        public void SmootherStep_OutsideZeroToOne_ClampsToEnds()
        {
            Assert.Equal(0.0, InterpolationMath.SmootherStep(-1));
            Assert.Equal(0.0, InterpolationMath.SmootherStep(0));
            Assert.Equal(1.0, InterpolationMath.SmootherStep(1));
            Assert.Equal(1.0, InterpolationMath.SmootherStep(2));
        }

        /// <summary>
        /// Proves that the cubic ease is exactly halfway at the halfway point, the result the fork's SmoothStep gives.
        /// </summary>
        [Fact]
        public void SmoothStep_Half_ReturnsHalf()
        {
            Assert.Equal(0.5, InterpolationMath.SmoothStep(0.5));
        }

        /// <summary>
        /// Proves that a NaN amount is refused, because the ease has no value between its ends for it.
        /// </summary>
        [Fact]
        public void SmoothStep_NaN_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => InterpolationMath.SmoothStep(double.NaN));
        }

        /// <summary>
        /// Proves that the ease holds 0 below the start and 1 above the end, so a transition never overshoots.
        /// </summary>
        [Fact]
        public void SmoothStep_OutsideZeroToOne_ClampsToEnds()
        {
            Assert.Equal(0.0, InterpolationMath.SmoothStep(-1));
            Assert.Equal(0.0, InterpolationMath.SmoothStep(0));
            Assert.Equal(1.0, InterpolationMath.SmoothStep(1));
            Assert.Equal(1.0, InterpolationMath.SmoothStep(2));
        }
    }
}
