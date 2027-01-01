// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms;
using AnointedAutomation.Algorithms.Statistics;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for the half-life weighted sum: recent events count more, the weight halves every half-life, and
    /// inputs that have no answer are refused.
    /// </summary>
    public class DecayTests
    {
        /// <summary>
        /// Proves that an age of halfLife over two gives the square root of one half: [8] with age 3.5 and a
        /// half-life of 7 gives about 5.6568542495, within 1e-9 of the stated value.
        /// </summary>
        [Fact]
        public void HalfLifeWeightedSum_AgeOfHalfLifeOverTwo_ComparesWithinTolerance()
        {
            double actual = Decay.HalfLifeWeightedSum(new double[] { 8 }, new double[] { 3.5 }, 7);
            double expected = 5.6568542495;
            Assert.True(Math.Abs(actual - expected) < 1e-9, "the weighted sum must match the stated value within 1e-9");
        }

        /// <summary>
        /// Proves that two empty arrays give an empty sum of 0.
        /// </summary>
        [Fact]
        public void HalfLifeWeightedSum_EmptyArrays_ReturnZero()
        {
            double result = Decay.HalfLifeWeightedSum(Array.Empty<double>(), Array.Empty<double>(), 7);
            Assert.Equal(0.0, result);
        }

        /// <summary>
        /// Proves that an infinite half-life is refused with ArgumentOutOfRangeException.
        /// </summary>
        [Fact]
        public void HalfLifeWeightedSum_InfiniteHalfLife_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Decay.HalfLifeWeightedSum(new double[] { 10 }, new double[] { 0 }, double.PositiveInfinity));
        }

        /// <summary>
        /// Proves that the half-life weighted sum is listed in the catalog with inProcessOnly set, because its double[]
        /// parameters cannot cross a command line.
        /// </summary>
        [Fact]
        public void HalfLifeWeightedSum_IsListedInTheCatalog()
        {
            AlgorithmInfo? info;
            Assert.True(AlgorithmCatalog.TryFind("half-life-weighted-sum", out info));
            Assert.NotNull(info);
            Assert.True(info.inProcessOnly);
        }

        /// <summary>
        /// Proves that arrays of different lengths are refused with ArgumentException.
        /// </summary>
        [Fact]
        public void HalfLifeWeightedSum_LengthMismatch_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => Decay.HalfLifeWeightedSum(new double[] { 10 }, new double[] { 0, 1 }, 7));
        }

        /// <summary>
        /// Proves that a NaN age is refused with ArgumentOutOfRangeException.
        /// </summary>
        [Fact]
        public void HalfLifeWeightedSum_NaNAge_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Decay.HalfLifeWeightedSum(new double[] { 10 }, new double[] { double.NaN }, 7));
        }

        /// <summary>
        /// Proves that a NaN half-life is refused with ArgumentOutOfRangeException.
        /// </summary>
        [Fact]
        public void HalfLifeWeightedSum_NaNHalfLife_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Decay.HalfLifeWeightedSum(new double[] { 10 }, new double[] { 0 }, double.NaN));
        }

        /// <summary>
        /// Proves that a NaN value is refused with ArgumentOutOfRangeException.
        /// </summary>
        [Fact]
        public void HalfLifeWeightedSum_NaNValue_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Decay.HalfLifeWeightedSum(new double[] { double.NaN }, new double[] { 0 }, 7));
        }

        /// <summary>
        /// Proves that a negative age is refused with ArgumentOutOfRangeException, at the first index and at a later
        /// index.
        /// </summary>
        [Fact]
        public void HalfLifeWeightedSum_NegativeAge_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Decay.HalfLifeWeightedSum(new double[] { 1 }, new double[] { -1 }, 7));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Decay.HalfLifeWeightedSum(new double[] { 10, 4 }, new double[] { 0, -1 }, 7));
        }

        /// <summary>
        /// Proves that a half-life below zero is refused with ArgumentOutOfRangeException.
        /// </summary>
        [Fact]
        public void HalfLifeWeightedSum_NegativeHalfLife_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Decay.HalfLifeWeightedSum(new double[] { 10 }, new double[] { 0 }, -1));
        }

        /// <summary>
        /// Proves that a null ages array is refused with ArgumentNullException.
        /// </summary>
        [Fact]
        public void HalfLifeWeightedSum_NullAges_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => Decay.HalfLifeWeightedSum(new double[] { 10 }, null!, 7));
        }

        /// <summary>
        /// Proves that a null values array is refused with ArgumentNullException.
        /// </summary>
        [Fact]
        public void HalfLifeWeightedSum_NullValues_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => Decay.HalfLifeWeightedSum(null!, new double[] { 0 }, 7));
        }

        /// <summary>
        /// Proves that an event at age zero counts fully: [10] with age 0 and a half-life of 7 gives 10.
        /// </summary>
        [Fact]
        public void HalfLifeWeightedSum_SingleEventAtAgeZero_ReturnsValue()
        {
            double result = Decay.HalfLifeWeightedSum(new double[] { 10 }, new double[] { 0 }, 7);
            Assert.Equal(10.0, result);
        }

        /// <summary>
        /// Proves that an event at one half-life counts half: [10] with age 7 and a half-life of 7 gives 5.
        /// </summary>
        [Fact]
        public void HalfLifeWeightedSum_SingleEventAtOneHalfLife_ReturnsHalf()
        {
            double result = Decay.HalfLifeWeightedSum(new double[] { 10 }, new double[] { 7 }, 7);
            Assert.Equal(5.0, result);
        }

        /// <summary>
        /// Proves that recent events count more and older events fade: [10, 4] with ages [14, 0] and a half-life of 7
        /// gives 10 * 0.25 + 4 = 6.5.
        /// </summary>
        [Fact]
        public void HalfLifeWeightedSum_TwoEvents_RecentCountsMore()
        {
            double result = Decay.HalfLifeWeightedSum(new double[] { 10, 4 }, new double[] { 14, 0 }, 7);
            Assert.Equal(6.5, result);
        }

        /// <summary>
        /// Proves that a half-life of zero is refused with ArgumentOutOfRangeException.
        /// </summary>
        [Fact]
        public void HalfLifeWeightedSum_ZeroHalfLife_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Decay.HalfLifeWeightedSum(new double[] { 10 }, new double[] { 0 }, 0));
        }

        /// <summary>
        /// Proves that a NaN or infinite value in the arrays is refused with ArgumentOutOfRangeException.
        /// </summary>
        [Fact]
        public void HalfLifeWeightedSum_InfiniteValue_Throws()
        {
            // Test infinite value in values
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Decay.HalfLifeWeightedSum(new double[] { double.PositiveInfinity }, new double[] { 0 }, 7));

            // Test infinite value in ages
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Decay.HalfLifeWeightedSum(new double[] { 10 }, new double[] { double.PositiveInfinity }, 7));
        }
    }
}
