// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Statistics.Tests
{
    /// <summary>
    /// Unit tests for the normal distribution: reference CDF values including the far tail, the density at the mean,
    /// invalid standard deviations and non-finite inputs.
    /// </summary>
    public class NormalDistributionTests
    {
        /// <summary>
        /// Proves that the standard normal CDF matches reference values at 0, 1.96 and -1, and that the far tail at
        /// -8 stays within 1e-10 relative of 6.22096057427178e-16 through Cody's approximation.
        /// </summary>
        [Fact]
        public void Cdf_ReferenceValues()
        {
            NormalDistribution standard = new NormalDistribution(0.0, 1.0);
            Assert.Equal(0.5, standard.Cdf(0.0), 14);
            Assert.Equal(0.9750021048517795, standard.Cdf(1.96), 14);
            Assert.Equal(0.15865525393145707, standard.Cdf(-1.0), 14);

            double expectedTail = 6.22096057427178e-16;
            double actualTail = standard.Cdf(-8.0);
            double relativeError = Math.Abs(actualTail - expectedTail) / expectedTail;
            Assert.True(relativeError <= 1e-10, "The relative error at -8 was " + relativeError + ".");
        }

        /// <summary>
        /// Proves that a standard deviation of 0, a negative value, NaN or infinity is refused at construction with
        /// ArgumentOutOfRangeException, because the normal density needs a positive finite scale.
        /// </summary>
        /// <param name="standardDeviation">The invalid standard deviation.</param>
        [Theory]
        [InlineData(0.0)]
        [InlineData(-1.0)]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        [InlineData(double.NegativeInfinity)]
        public void Ctor_InvalidSigma_Throws(double standardDeviation)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new NormalDistribution(0.0, standardDeviation));
        }

        /// <summary>
        /// Proves that the standard normal density at the mean is 1 / sqrt(2 pi) = 0.3989422804014327.
        /// </summary>
        [Fact]
        public void Pdf_AtMean()
        {
            NormalDistribution standard = new NormalDistribution(0.0, 1.0);
            Assert.Equal(0.3989422804014327, standard.Pdf(0.0), 14);
        }

        /// <summary>
        /// Proves that a NaN or infinite value passed to Pdf or Cdf is refused with ArgumentOutOfRangeException.
        /// </summary>
        /// <param name="nonFinite">The non-finite value.</param>
        [Theory]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        [InlineData(double.NegativeInfinity)]
        public void Pdf_Cdf_NonFinite_Throws(double nonFinite)
        {
            NormalDistribution standard = new NormalDistribution(0.0, 1.0);
            Assert.Throws<ArgumentOutOfRangeException>(() => standard.Pdf(nonFinite));
            Assert.Throws<ArgumentOutOfRangeException>(() => standard.Cdf(nonFinite));
        }
    }
}
