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
    }
}
