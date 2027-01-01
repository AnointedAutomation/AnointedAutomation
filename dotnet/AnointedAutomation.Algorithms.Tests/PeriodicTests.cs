// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Algorithms.Scheduling;
using System;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for the periodic schedule: floor division with a negative instant, the next occurrence strictly
    /// after a given instant, and input that has no answer being refused.
    /// </summary>
    public class PeriodicTests
    {
        /// <summary>Proves NextOccurrence returns 0 for after -5 with anchor 0 and period 10.</summary>
        [Fact]
        public void NextOccurrence_MinusFive_ReturnsZero()
        {
            Assert.Equal(0L, Periodic.NextOccurrence(-5, 0, 10));
        }

        /// <summary>Proves NextOccurrence throws OverflowException when the next occurrence would exceed long.MaxValue.</summary>
        [Fact]
        public void NextOccurrence_Overflow_Throws()
        {
            long anchor = long.MaxValue - 100;
            Assert.Throws<OverflowException>(() => Periodic.NextOccurrence(anchor + 5, anchor, 200));
        }

        /// <summary>Proves a non-positive period throws ArgumentOutOfRangeException.</summary>
        [Fact]
        public void NextOccurrence_PeriodZero_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Periodic.NextOccurrence(0, 0, 0));
        }

        /// <summary>Proves NextOccurrence returns 40 for after 30 with anchor 0 and period 10.</summary>
        [Fact]
        public void NextOccurrence_Thirty_ReturnsForty()
        {
            Assert.Equal(40L, Periodic.NextOccurrence(30, 0, 10));
        }

        /// <summary>Proves NextOccurrence returns 30 for after 25 with anchor 0 and period 10.</summary>
        [Fact]
        public void NextOccurrence_TwentyFive_ReturnsThirty()
        {
            Assert.Equal(30L, Periodic.NextOccurrence(25, 0, 10));
        }

        /// <summary>Proves PeriodIndex rounds toward minus infinity, so -1 yields -1.</summary>
        [Fact]
        public void PeriodIndex_MinusOne_ReturnsMinusOne()
        {
            Assert.Equal(-1L, Periodic.PeriodIndex(-1, 0, 10));
        }

        /// <summary>Proves overflow throws OverflowException.</summary>
        [Fact]
        public void PeriodIndex_Overflow_Throws()
        {
            Assert.Throws<OverflowException>(() => Periodic.PeriodIndex(long.MaxValue, long.MinValue, 10));
        }

        /// <summary>Proves a non-positive period throws ArgumentOutOfRangeException.</summary>
        [Fact]
        public void PeriodIndex_PeriodZero_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Periodic.PeriodIndex(0, 0, 0));
        }

        /// <summary>Proves PeriodIndex returns 2 for instant 25 with anchor 0 and period 10.</summary>
        [Fact]
        public void PeriodIndex_TwentyFive_ReturnsTwo()
        {
            Assert.Equal(2L, Periodic.PeriodIndex(25, 0, 10));
        }

        /// <summary>Proves PeriodIndex returns 0 for instant 0 with anchor 0 and period 10.</summary>
        [Fact]
        public void PeriodIndex_Zero_ReturnsZero()
        {
            Assert.Equal(0L, Periodic.PeriodIndex(0, 0, 10));
        }
    }
}
