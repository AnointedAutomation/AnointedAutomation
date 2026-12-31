// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Statistics.Tests
{
    /// <summary>
    /// Unit tests for descriptive statistics: known vectors, empty and singleton rules, non-finite observations and
    /// the large-offset stability the one-pass algorithm promises.
    /// </summary>
    public class DescriptiveTests
    {
        private static readonly double[] KnownVector = new double[] { 2, 4, 4, 4, 5, 5, 7, 9 };

        /// <summary>
        /// Proves that every descriptive function refuses an empty span with ArgumentException, because the mean,
        /// median and variance of no observations are undefined.
        /// </summary>
        /// <param name="functionName">The function to call.</param>
        [Theory]
        [InlineData("Mean")]
        [InlineData("Median")]
        [InlineData("SampleVariance")]
        [InlineData("PopulationVariance")]
        [InlineData("SampleStandardDeviation")]
        [InlineData("PopulationStandardDeviation")]
        public void Empty_Throws(string functionName)
        {
            double[] empty = Array.Empty<double>();
            Assert.Throws<ArgumentException>(() => Invoke(functionName, empty));
        }

        /// <summary>
        /// Proves that Welford's one-pass algorithm keeps precision when the values are 1e9 plus a small spread:
        /// 1e9 + [4, 7, 13, 16] has a sample variance of 30 within 1e-9, which the naive sum-of-squares formula can
        /// lose to cancellation.
        /// </summary>
        [Fact]
        public void LargeOffset_SmallVariance_Stable()
        {
            double[] values = new double[] { 1e9 + 4, 1e9 + 7, 1e9 + 13, 1e9 + 16 };
            double variance = Descriptive.SampleVariance(values);
            Assert.True(Math.Abs(variance - 30.0) <= 1e-9, "The sample variance was " + variance + ".");
        }

        /// <summary>
        /// Proves that the mean of the known vector [2, 4, 4, 4, 5, 5, 7, 9] is 5, the hand-checked oracle value.
        /// </summary>
        [Fact]
        public void Mean_KnownVector()
        {
            AssertRelative(5.0, Descriptive.Mean(KnownVector), 1e-12);
        }

        /// <summary>
        /// Proves that the median is the middle value for an odd count and the average of the two middle values for
        /// an even count, independent of input order.
        /// </summary>
        [Fact]
        public void Median_OddAndEven()
        {
            AssertRelative(2.0, Descriptive.Median(new double[] { 3, 1, 2 }), 1e-12);
            AssertRelative(2.5, Descriptive.Median(new double[] { 4, 1, 3, 2 }), 1e-12);
        }

        /// <summary>
        /// Proves that every descriptive function refuses NaN, positive infinity and negative infinity with
        /// ArgumentOutOfRangeException, and names the index of the bad observation.
        /// </summary>
        /// <param name="nonFinite">The non-finite observation.</param>
        [Theory]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        [InlineData(double.NegativeInfinity)]
        public void NonFinite_Throws(double nonFinite)
        {
            double[] values = new double[] { 1.0, nonFinite };
            string[] functions = new string[]
            {
                "Mean",
                "Median",
                "SampleVariance",
                "PopulationVariance",
                "SampleStandardDeviation",
                "PopulationStandardDeviation",
            };

            foreach (string functionName in functions)
            {
                ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(
                    () => Invoke(functionName, values));
                Assert.Contains("index 1", error.Message);
            }
        }

        /// <summary>
        /// Proves that the population variance of [2, 4, 4, 4, 5, 5, 7, 9] is 4 and its population standard
        /// deviation is 2, the exact values by the definition with divisor n.
        /// </summary>
        [Fact]
        public void PopulationVariance_KnownVector()
        {
            AssertRelative(4.0, Descriptive.PopulationVariance(KnownVector), 1e-12);
            AssertRelative(2.0, Descriptive.PopulationStandardDeviation(KnownVector), 1e-12);
        }

        /// <summary>
        /// Proves that the sample variance of [2, 4, 4, 4, 5, 5, 7, 9] is 32/7, the exact value with divisor n - 1.
        /// </summary>
        [Fact]
        public void SampleVariance_KnownVector()
        {
            AssertRelative(32.0 / 7.0, Descriptive.SampleVariance(KnownVector), 1e-12);
        }

        /// <summary>
        /// Proves the singleton boundary: population variance and standard deviation of one value are 0, while
        /// sample variance and standard deviation throw ArgumentException because the divisor n - 1 is zero.
        /// </summary>
        [Fact]
        public void Singleton_PopulationZero_SampleThrows()
        {
            double[] single = new double[] { 7.0 };
            Assert.Equal(0.0, Descriptive.PopulationVariance(single));
            Assert.Equal(0.0, Descriptive.PopulationStandardDeviation(single));
            Assert.Throws<ArgumentException>(() => Descriptive.SampleVariance(single));
            Assert.Throws<ArgumentException>(() => Descriptive.SampleStandardDeviation(single));
        }

        private static void AssertRelative(double expected, double actual, double tolerance)
        {
            double difference = Math.Abs(actual - expected);
            double scale = Math.Max(Math.Abs(expected), Math.Abs(actual));
            Assert.True(difference <= tolerance * scale, "Expected " + expected + " but got " + actual + ".");
        }

        private static double Invoke(string functionName, ReadOnlySpan<double> values)
        {
            switch (functionName)
            {
                case "Mean":
                    return Descriptive.Mean(values);
                case "Median":
                    return Descriptive.Median(values);
                case "SampleVariance":
                    return Descriptive.SampleVariance(values);
                case "PopulationVariance":
                    return Descriptive.PopulationVariance(values);
                case "SampleStandardDeviation":
                    return Descriptive.SampleStandardDeviation(values);
                case "PopulationStandardDeviation":
                    return Descriptive.PopulationStandardDeviation(values);
                default:
                    throw new ArgumentOutOfRangeException(nameof(functionName), functionName, "Unknown function.");
            }
        }
    }
}
