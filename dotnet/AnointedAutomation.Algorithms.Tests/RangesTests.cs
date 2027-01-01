// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms.Ranges;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for the range algorithms: clamping holds the limits, snapping lands on a step, the range check counts
    /// both bounds, and an input with no answer is refused.
    /// </summary>
    public class RangesTests
    {
        /// <summary>
        /// Proves that a value above the ceiling comes back as the ceiling, the result the fork's Clamp(double) gives.
        /// </summary>
        [Fact]
        public void Clamp_AboveMax_ReturnsMax()
        {
            Assert.Equal(10.0, RangeMath.Clamp(12, 0, 10));
        }

        /// <summary>
        /// Proves that a value below the floor comes back as the floor, so a limit holds in both directions.
        /// </summary>
        [Fact]
        public void Clamp_BelowMin_ReturnsMin()
        {
            Assert.Equal(0.0, RangeMath.Clamp(-5, 0, 10));
        }

        /// <summary>
        /// Proves that a value inside the limits comes back unchanged, so clamping only moves what is outside.
        /// </summary>
        [Fact]
        public void Clamp_Inside_ReturnsValue()
        {
            Assert.Equal(5.0, RangeMath.Clamp(5, 0, 10));
            Assert.Equal(0.0, RangeMath.Clamp(5, 0, 0));
        }

        /// <summary>
        /// Proves that a maximum below the minimum is refused, because no value can be kept inside such a range.
        /// </summary>
        [Fact]
        public void Clamp_MaxBelowMin_Throws()
        {
            Assert.Throws<ArgumentException>(() => RangeMath.Clamp(5, 10, 0));
        }

        /// <summary>
        /// Proves that a NaN argument is refused, because a limit check on NaN would silently return the value.
        /// </summary>
        [Fact]
        public void Clamp_NaN_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RangeMath.Clamp(double.NaN, 0, 10));
            Assert.Throws<ArgumentOutOfRangeException>(() => RangeMath.Clamp(5, double.NaN, 10));
        }

        /// <summary>
        /// Proves that both bounds count, so a value on either end is inside the range, as the fork's IsInRange(int)
        /// says.
        /// </summary>
        [Fact]
        public void IsInRange_BoundsIncluded_ReturnsTrue()
        {
            Assert.True(RangeMath.IsInRange(1, 1, 10));
            Assert.True(RangeMath.IsInRange(5, 1, 10));
            Assert.True(RangeMath.IsInRange(10, 1, 10));
        }

        /// <summary>
        /// Proves that a maximum below the minimum is refused, because no value can be inside such a range.
        /// </summary>
        [Fact]
        public void IsInRange_MaxBelowMin_Throws()
        {
            Assert.Throws<ArgumentException>(() => RangeMath.IsInRange(5, 10, 0));
        }

        /// <summary>
        /// Proves that a value below the minimum or above the maximum is outside, so the check tells both misses.
        /// </summary>
        [Fact]
        public void IsInRange_Outside_ReturnsFalse()
        {
            Assert.False(RangeMath.IsInRange(0, 1, 10));
            Assert.False(RangeMath.IsInRange(11, 1, 10));
        }

        /// <summary>
        /// Proves that a value already on a step stays where it is, so snapping is stable when it runs twice.
        /// </summary>
        [Fact]
        public void Snap_AlreadyOnStep_ReturnsSame()
        {
            Assert.Equal(1.25, RangeMath.Snap(1.25, 0.05), 12);
        }

        /// <summary>
        /// Proves that a halfway value goes away from zero, as the fork's MidpointRounding.AwayFromZero asks.
        /// </summary>
        [Fact]
        public void Snap_Halfway_RoundsAwayFromZero()
        {
            Assert.Equal(4.0, RangeMath.Snap(3.5, 1));
            Assert.Equal(-4.0, RangeMath.Snap(-3.5, 1));
        }

        /// <summary>
        /// Proves that a NaN argument is refused, because a snap of NaN has no step to land on.
        /// </summary>
        [Fact]
        public void Snap_NaN_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RangeMath.Snap(double.NaN, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => RangeMath.Snap(1.23, double.NaN));
        }

        /// <summary>
        /// Proves that 1.23 snaps to 1.25 at a step of five cents, the result the fork's Snap(double) gives.
        /// </summary>
        [Fact]
        public void Snap_NearestStep_ReturnsMultiple()
        {
            Assert.Equal(1.25, RangeMath.Snap(1.23, 0.05), 12);
        }

        /// <summary>
        /// Proves that a step of zero or less is refused, because the fork returns the value unchanged for a zero step.
        /// </summary>
        [Fact]
        public void Snap_StepZeroOrNegative_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RangeMath.Snap(1.23, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => RangeMath.Snap(1.23, -0.05));
            Assert.Throws<ArgumentOutOfRangeException>(() => RangeMath.Snap(1.23, double.PositiveInfinity));
        }

        /// <summary>
        /// Proves that a NaN value or bound is refused, because no band can be compared against it.
        /// </summary>
        [Fact]
        public void StepIndex_NaN_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => RangeMath.StepIndex(new double[] { 100 }, double.NaN, true));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => RangeMath.StepIndex(new double[] { double.NaN }, 5, true));
        }

        /// <summary>
        /// Proves that no bounds answer zero, because every value is past the last of no bounds.
        /// </summary>
        [Fact]
        public void StepIndex_NoBounds_ReturnsZero()
        {
            Assert.Equal(0, RangeMath.StepIndex(Array.Empty<double>(), 5, true));
        }

        /// <summary>
        /// Proves that bounds that do not strictly rise are refused, because a value could belong to either band.
        /// </summary>
        [Fact]
        public void StepIndex_NotAscending_Throws()
        {
            Assert.Throws<ArgumentException>(() => RangeMath.StepIndex(new double[] { 100, 100 }, 5, true));
            Assert.Throws<ArgumentException>(() => RangeMath.StepIndex(new double[] { 500, 100 }, 5, true));
        }

        /// <summary>
        /// Proves that a null bounds array is refused, because no band can be chosen from no array at all.
        /// </summary>
        [Fact]
        public void StepIndex_NullBounds_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => RangeMath.StepIndex(null!, 5, true));
        }

        /// <summary>
        /// Proves that an exclusive upper bound leaves a value equal to the bound for the next band, and answers the
        /// number of bounds when the value is at or above all of them.
        /// </summary>
        [Fact]
        public void StepIndex_UpperExclusive_ReturnsNextBound()
        {
            double[] bounds = new double[] { 100, 500 };

            Assert.Equal(0, RangeMath.StepIndex(bounds, 99, false));
            Assert.Equal(1, RangeMath.StepIndex(bounds, 100, false));
            Assert.Equal(2, RangeMath.StepIndex(bounds, 500, false));
        }

        /// <summary>
        /// Proves that an inclusive upper bound takes a value equal to the bound into the band it ends and answers the
        /// number of bounds when the value is above all of them.
        /// </summary>
        [Fact]
        public void StepIndex_UpperInclusive_ReturnsFirstReachingBound()
        {
            double[] bounds = new double[] { 250, 1000 };

            Assert.Equal(0, RangeMath.StepIndex(bounds, 100, true));
            Assert.Equal(0, RangeMath.StepIndex(bounds, 250, true));
            Assert.Equal(1, RangeMath.StepIndex(bounds, 251, true));
            Assert.Equal(2, RangeMath.StepIndex(bounds, 5000, true));
        }
    }
}
