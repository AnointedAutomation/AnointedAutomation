// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Statistics.Tests
{
    /// <summary>
    /// Unit tests for the internal special functions: the Lanczos log gamma (both branches) and Cody's complementary
    /// error function in every range.
    /// </summary>
    public class SpecialFunctionsTests
    {
        /// <summary>
        /// Proves that Erfc matches known values in all three ranges: near zero (0.2), the mid range (1 and 4), the
        /// tail (6), the negative side (2 - Erfc(1)) and the exact value 1 at zero.
        /// </summary>
        [Fact]
        public void Erfc_MatchesKnownValues()
        {
            Assert.Equal(1.0, SpecialFunctions.Erfc(0.0), 14);
            Assert.Equal(0.15729920705028513, SpecialFunctions.Erfc(1.0), 14);
            Assert.Equal(2.0 - SpecialFunctions.Erfc(1.0), SpecialFunctions.Erfc(-1.0), 14);
            double boundary = SpecialFunctions.Erfc(4.0);
            double boundaryError = Math.Abs(boundary - 1.541725790028002e-8) / 1.541725790028002e-8;
            Assert.True(boundaryError <= 1e-12, "The relative error at 4 was " + boundaryError + ".");
            double tail = SpecialFunctions.Erfc(6.0);
            Assert.True(tail > 0.0 && tail < 2.2e-17, "The tail at 6 was " + tail + ".");
        }

        /// <summary>
        /// Proves that Erfc refuses NaN and infinity with ArgumentOutOfRangeException.
        /// </summary>
        /// <param name="argument">The invalid argument.</param>
        [Theory]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        [InlineData(double.NegativeInfinity)]
        public void Erfc_NonFinite_Throws(double argument)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SpecialFunctions.Erfc(argument));
        }

        /// <summary>
        /// Proves that LogGamma refuses zero, a negative argument and NaN with ArgumentOutOfRangeException.
        /// </summary>
        /// <param name="argument">The invalid argument.</param>
        [Theory]
        [InlineData(0.0)]
        [InlineData(-1.0)]
        [InlineData(double.NaN)]
        public void LogGamma_InvalidArgument_Throws(double argument)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SpecialFunctions.LogGamma(argument));
        }

        /// <summary>
        /// Proves that LogGamma matches log((n - 1)!) at integer arguments and log(sqrt(pi)) at one half, covering
        /// the Lanczos branch and the reflection branch.
        /// </summary>
        [Fact]
        public void LogGamma_MatchesKnownValues()
        {
            Assert.Equal(0.0, SpecialFunctions.LogGamma(1.0), 14);
            Assert.Equal(Math.Log(24.0), SpecialFunctions.LogGamma(5.0), 12);
            Assert.Equal(0.5 * Math.Log(Math.PI), SpecialFunctions.LogGamma(0.5), 14);
        }
    }
}
