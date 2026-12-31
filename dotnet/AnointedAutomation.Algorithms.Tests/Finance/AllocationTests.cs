// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms.Finance;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests.Finance
{
    /// <summary>
    /// Unit tests for largest-remainder allocation: rounded parts keep the exact total and invalid inputs are refused.
    /// </summary>
    public class AllocationTests
    {
        /// <summary>
        /// Proves that a decimals value outside 0 to 10 is refused, because the unit would be undefined or unsupported.
        /// </summary>
        [Fact]
        public void LargestRemainder_DecimalsOutOfRange_Throws()
        {
            ArgumentOutOfRangeException low = Assert.Throws<ArgumentOutOfRangeException>(() => Allocation.LargestRemainder(1m, new decimal[] { 1m }, -1));
            ArgumentOutOfRangeException high = Assert.Throws<ArgumentOutOfRangeException>(() => Allocation.LargestRemainder(1m, new decimal[] { 1m }, 11));

            Assert.Equal("decimals", low.ParamName);
            Assert.Equal("decimals", high.ParamName);
        }

        /// <summary>
        /// Proves that an empty weights array is refused, because a total cannot be split across no parts.
        /// </summary>
        [Fact]
        public void LargestRemainder_EmptyWeights_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => Allocation.LargestRemainder(1m, Array.Empty<decimal>(), 2));

            Assert.Equal("weights", error.ParamName);
        }

        /// <summary>
        /// Proves that a total split into equal thirds gives one extra unit to the first part by lower-index tie break
        /// and that the rounded parts still sum to the exact total.
        /// </summary>
        [Fact]
        public void LargestRemainder_EqualThirds_SplitsExactly()
        {
            decimal[] result = Allocation.LargestRemainder(100.00m, new decimal[] { 1m, 1m, 1m }, 2);

            Assert.Equal(new decimal[] { 33.34m, 33.33m, 33.33m }, result);
            Assert.Equal(100.00m, Sum(result));
        }

        /// <summary>
        /// Proves that a negative total is refused, because the split has no meaning below zero.
        /// </summary>
        [Fact]
        public void LargestRemainder_NegativeTotal_Throws()
        {
            ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(() => Allocation.LargestRemainder(-1m, new decimal[] { 1m }, 2));

            Assert.Equal("total", error.ParamName);
        }

        /// <summary>
        /// Proves that a negative weight is refused, because a part cannot take a negative share.
        /// </summary>
        [Fact]
        public void LargestRemainder_NegativeWeight_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => Allocation.LargestRemainder(1m, new decimal[] { 1m, -1m }, 2));

            Assert.Equal("weights", error.ParamName);
        }

        /// <summary>
        /// Proves that a null weights array is refused, because there is no split to compute.
        /// </summary>
        [Fact]
        public void LargestRemainder_NullWeights_Throws()
        {
            ArgumentNullException error = Assert.Throws<ArgumentNullException>(() => Allocation.LargestRemainder(1m, null!, 2));

            Assert.Equal("weights", error.ParamName);
        }

        /// <summary>
        /// Proves that a small total distributes single decimal units by largest remainder and lower-index tie break.
        /// </summary>
        [Fact]
        public void LargestRemainder_SmallTotal_DistributesUnits()
        {
            decimal[] result = Allocation.LargestRemainder(0.05m, new decimal[] { 1m, 1m, 1m }, 2);

            Assert.Equal(new decimal[] { 0.02m, 0.02m, 0.01m }, result);
            Assert.Equal(0.05m, Sum(result));
        }

        /// <summary>
        /// Proves that a total not representable as whole units at the requested precision is refused, because it cannot
        /// be split exactly.
        /// </summary>
        [Fact]
        public void LargestRemainder_TotalNotMultipleOfUnit_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => Allocation.LargestRemainder(1.234m, new decimal[] { 1m }, 2));

            Assert.Equal("total", error.ParamName);
        }

        /// <summary>
        /// Proves that a weighted split gives each part its exact rounded share when no remainder tie needs breaking.
        /// </summary>
        [Fact]
        public void LargestRemainder_WeightedSplit_SplitsExactly()
        {
            decimal[] result = Allocation.LargestRemainder(10m, new decimal[] { 3m, 1m }, 2);

            Assert.Equal(new decimal[] { 7.50m, 2.50m }, result);
            Assert.Equal(10m, Sum(result));
        }

        /// <summary>
        /// Proves that a zero-weight sum is refused, because there is no proportion to divide by.
        /// </summary>
        [Fact]
        public void LargestRemainder_ZeroWeightSum_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => Allocation.LargestRemainder(10m, new decimal[] { 0m, 0m }, 2));

            Assert.Equal("weights", error.ParamName);
        }

        /// <summary>
        /// Proves that a zero weight receives nothing while the full total goes to the weighted part.
        /// </summary>
        [Fact]
        public void LargestRemainder_ZeroWeight_GivesNothingToZeroWeight()
        {
            decimal[] result = Allocation.LargestRemainder(1m, new decimal[] { 0m, 5m }, 2);

            Assert.Equal(new decimal[] { 0.00m, 1.00m }, result);
            Assert.Equal(1m, Sum(result));
        }

        private static decimal Sum(decimal[] values)
        {
            decimal total = 0m;
            for (int i = 0; i < values.Length; i++)
            {
                total = total + values[i];
            }

            return total;
        }
    }
}
