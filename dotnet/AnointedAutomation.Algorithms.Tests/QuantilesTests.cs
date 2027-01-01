// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms.Statistics;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for the percentile algorithm: it returns the Hyndman-Fan type 7 quantile, leaves the input unchanged,
    /// and refuses inputs that have no defined answer.
    /// </summary>
    public class QuantilesTests
    {
        /// <summary>
        /// Proves the type 7 midpoint case: for [1,2,3,4] at p 0.5 the rank is 1.5 so the result is halfway between 2 and 3.
        /// </summary>
        [Fact]
        public void Percentile_Middle_ReturnsMedian()
        {
            double result = Quantiles.Percentile(new double[] { 1, 2, 3, 4 }, 0.5);

            Assert.Equal(2.5, result, 9);
        }

        /// <summary>
        /// Proves linear interpolation between ranks: for [1,2,3,4] at p 0.95 the position is 2.85 so the result is 3.85.
        /// </summary>
        [Fact]
        public void Percentile_P95_ReturnsInterpolatedValue()
        {
            double result = Quantiles.Percentile(new double[] { 1, 2, 3, 4 }, 0.95);

            Assert.Equal(3.85, result, 9);
        }

        /// <summary>
        /// Proves the input order does not matter and the original array is not modified, because the percentile is defined over sorted samples.
        /// </summary>
        [Fact]
        public void Percentile_UnsortedInput_SortsCopyAndLeavesInputUnchanged()
        {
            double[] values = new double[] { 4, 1, 3, 2 };

            double result = Quantiles.Percentile(values, 0.5);

            Assert.Equal(2.5, result, 9);
            Assert.Equal(new double[] { 4, 1, 3, 2 }, values);
        }

        /// <summary>
        /// Proves the single-sample boundary: with one value every fraction maps to that value.
        /// </summary>
        [Fact]
        public void Percentile_SingleValue_ReturnsThatValue()
        {
            double result = Quantiles.Percentile(new double[] { 5 }, 0.3);

            Assert.Equal(5.0, result, 9);
        }

        /// <summary>
        /// Proves the p=0 and p=1 boundaries return the minimum and maximum of the sample.
        /// </summary>
        [Fact]
        public void Percentile_ZeroAndOne_ReturnsMinAndMax()
        {
            double[] values = new double[] { 1, 2, 3, 4 };

            double min = Quantiles.Percentile(values, 0);
            double max = Quantiles.Percentile(values, 1);

            Assert.Equal(1.0, min, 9);
            Assert.Equal(4.0, max, 9);
        }

        /// <summary>
        /// Proves a fraction outside [0,1] is refused, because it does not name a position inside the sample.
        /// </summary>
        [Fact]
        public void Percentile_FractionOutsideRange_Throws()
        {
            ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(
                () => Quantiles.Percentile(new double[] { 1, 2, 3, 4 }, 1.5));

            Assert.Equal("p", error.ParamName);
        }

        /// <summary>
        /// Proves a NaN fraction is refused, because no rank can be computed from it.
        /// </summary>
        [Fact]
        public void Percentile_NaNFraction_Throws()
        {
            ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(
                () => Quantiles.Percentile(new double[] { 1, 2, 3, 4 }, double.NaN));

            Assert.Equal("p", error.ParamName);
        }

        /// <summary>
        /// Proves a null sample is refused with a clear argument error.
        /// </summary>
        [Fact]
        public void Percentile_NullValues_Throws()
        {
            ArgumentNullException error = Assert.Throws<ArgumentNullException>(
                () => Quantiles.Percentile(null!, 0.5));

            Assert.Equal("values", error.ParamName);
        }

        /// <summary>
        /// Proves an empty sample is refused, because no percentile exists for no data.
        /// </summary>
        [Fact]
        public void Percentile_EmptyValues_Throws()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(
                () => Quantiles.Percentile(Array.Empty<double>(), 0.5));

            Assert.Equal("values", error.ParamName);
        }

        /// <summary>
        /// Proves a NaN sample value is refused, because it would poison ordering and the result.
        /// </summary>
        [Fact]
        public void Percentile_NaNValue_Throws()
        {
            ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(
                () => Quantiles.Percentile(new double[] { 1.0, double.NaN, 2.0 }, 0.5));

            Assert.Equal("values", error.ParamName);
        }
    }
}
