// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms.Color;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for the sRGB conversions: mid grey becomes the value the Stride fork gives in both directions, the
    /// ends stay at the ends, a round trip returns the input, and NaN is refused.
    /// </summary>
    public class SrgbColorTests
    {
        /// <summary>
        /// Proves that mid grey on screen becomes 0.21404114048223255 in linear light, the result the fork's
        /// SRgbToLinear gives.
        /// </summary>
        [Fact]
        public void SRgbToLinear_Half_ReturnsLinearGrey()
        {
            Assert.Equal(0.21404114048223255, SrgbColor.SRgbToLinear(0.5), 12);
        }

        /// <summary>
        /// Proves that black stays black and white stays white, so the ends of the scale survive the conversion.
        /// </summary>
        [Fact]
        public void SRgbToLinear_Ends_ReturnThemselves()
        {
            Assert.Equal(0.0, SrgbColor.SRgbToLinear(0));
            Assert.Equal(1.0, SrgbColor.SRgbToLinear(1));
        }

        /// <summary>
        /// Proves that NaN is refused, because a channel with no number has no brightness to convert.
        /// </summary>
        [Fact]
        public void SRgbToLinear_NaN_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SrgbColor.SRgbToLinear(double.NaN));
        }

        /// <summary>
        /// Proves that mid linear light becomes 0.7353569830524495 on screen, the result the fork's LinearToSRgb gives.
        /// </summary>
        [Fact]
        public void LinearToSRgb_Half_ReturnsEncodedGrey()
        {
            Assert.Equal(0.7353569830524495, SrgbColor.LinearToSRgb(0.5), 12);
        }

        /// <summary>
        /// Proves that black stays black and white stays white, so the ends of the scale survive the conversion back.
        /// White comes back as 0.9999999999999999, which is the fork's own floating point result.
        /// </summary>
        [Fact]
        public void LinearToSRgb_Ends_ReturnThemselves()
        {
            Assert.Equal(0.0, SrgbColor.LinearToSRgb(0));
            Assert.Equal(1.0, SrgbColor.LinearToSRgb(1), 12);
        }

        /// <summary>
        /// Proves that converting to linear light and back returns the original channel, so the two methods are
        /// inverses of each other.
        /// </summary>
        [Fact]
        public void Conversions_RoundTrip_ReturnTheInput()
        {
            Assert.Equal(0.5, SrgbColor.LinearToSRgb(SrgbColor.SRgbToLinear(0.5)), 12);
            Assert.Equal(0.73, SrgbColor.SRgbToLinear(SrgbColor.LinearToSRgb(0.73)), 12);
        }

        /// <summary>
        /// Proves that NaN is refused, because a channel with no number has no screen value to convert to.
        /// </summary>
        [Fact]
        public void LinearToSRgb_NaN_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SrgbColor.LinearToSRgb(double.NaN));
        }
    }
}
