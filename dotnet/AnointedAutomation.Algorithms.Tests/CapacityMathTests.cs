// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms.Scheduling;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for capacity counting: the count is how many whole jobs fit after a reserve, capped at a maximum, and
    /// an input with no answer is refused.
    /// </summary>
    public class CapacityMathTests
    {
        /// <summary>
        /// Proves that a cost of zero is refused, because no number of zero-cost jobs can be counted.
        /// </summary>
        [Fact]
        public void FitCount_CostPerJobZero_Throws()
        {
            ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(
                () => CapacityMath.FitCount(10, 0, 0, 3));

            Assert.Equal("costPerJob", error.ParamName);
        }

        /// <summary>
        /// Proves the exact-fit boundary: a whole number of jobs with no remainder returns that count.
        /// </summary>
        [Fact]
        public void FitCount_ExactFit_ReturnsCount()
        {
            int count = CapacityMath.FitCount(36, 0, 18, 10);

            Assert.Equal(2, count);
        }

        /// <summary>
        /// Proves the reserve boundary: when free capacity is below the reserve, no jobs fit.
        /// </summary>
        [Fact]
        public void FitCount_FreeBelowReserve_ReturnsZero()
        {
            int count = CapacityMath.FitCount(10, 16, 18, 3);

            Assert.Equal(0, count);
        }

        /// <summary>
        /// Proves the core count: (free - reserve) / cost gives 2 whole jobs when 48 units remain and each costs 18.
        /// </summary>
        [Fact]
        public void FitCount_FreeMinusReserveOverCost_ReturnsWholeCount()
        {
            int count = CapacityMath.FitCount(64, 16, 18, 3);

            Assert.Equal(2, count);
        }

        /// <summary>
        /// Proves the cap: when more jobs fit than the maximum allows, the result is clamped to the maximum.
        /// </summary>
        [Fact]
        public void FitCount_MoreFitThanMax_ReturnsMax()
        {
            int count = CapacityMath.FitCount(100, 0, 10, 3);

            Assert.Equal(3, count);
        }

        /// <summary>
        /// Proves that a negative maximum is refused, because a negative cap cannot bound a count.
        /// </summary>
        [Fact]
        public void FitCount_NegativeMaxJobs_Throws()
        {
            ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(
                () => CapacityMath.FitCount(10, 0, 1, -1));

            Assert.Equal("maxJobs", error.ParamName);
        }

        /// <summary>
        /// Proves that a negative reserve is refused, because keeping less than no capacity has no meaning.
        /// </summary>
        [Fact]
        public void FitCount_NegativeReserve_Throws()
        {
            ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(
                () => CapacityMath.FitCount(10, -1, 1, 3));

            Assert.Equal("reserve", error.ParamName);
        }
    }
}
