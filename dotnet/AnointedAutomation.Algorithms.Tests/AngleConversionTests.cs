// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms.Angles;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for the angle conversions: each one turns a half turn into the value the Stride fork gives, maps zero
    /// to zero, and refuses NaN rather than answering with NaN.
    /// </summary>
    public class AngleConversionTests
    {
        /// <summary>
        /// Proves that a half turn in degrees becomes pi radians, the result the fork's DegreesToRadians gives.
        /// </summary>
        [Fact]
        public void DegreesToRadians_HalfTurn_ReturnsPi()
        {
            Assert.Equal(Math.PI, AngleConversion.DegreesToRadians(180), 12);
            Assert.Equal(0.0, AngleConversion.DegreesToRadians(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => AngleConversion.DegreesToRadians(double.NaN));
        }

        /// <summary>
        /// Proves that pi radians become 180 degrees, the result the fork's RadiansToDegrees gives.
        /// </summary>
        [Fact]
        public void RadiansToDegrees_HalfTurn_Returns180()
        {
            Assert.Equal(180.0, AngleConversion.RadiansToDegrees(Math.PI), 12);
            Assert.Equal(0.0, AngleConversion.RadiansToDegrees(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => AngleConversion.RadiansToDegrees(double.NaN));
        }

        /// <summary>
        /// Proves that a half turn in degrees becomes half a revolution, the result the fork's DegreesToRevolutions
        /// gives.
        /// </summary>
        [Fact]
        public void DegreesToRevolutions_HalfTurn_ReturnsHalf()
        {
            Assert.Equal(0.5, AngleConversion.DegreesToRevolutions(180), 12);
            Assert.Equal(0.0, AngleConversion.DegreesToRevolutions(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => AngleConversion.DegreesToRevolutions(double.NaN));
        }

        /// <summary>
        /// Proves that half a revolution becomes 180 degrees, the result the fork's RevolutionsToDegrees gives.
        /// </summary>
        [Fact]
        public void RevolutionsToDegrees_HalfTurn_Returns180()
        {
            Assert.Equal(180.0, AngleConversion.RevolutionsToDegrees(0.5), 12);
            Assert.Equal(0.0, AngleConversion.RevolutionsToDegrees(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => AngleConversion.RevolutionsToDegrees(double.NaN));
        }

        /// <summary>
        /// Proves that pi radians become half a revolution, the result the fork's RadiansToRevolutions gives.
        /// </summary>
        [Fact]
        public void RadiansToRevolutions_HalfTurn_ReturnsHalf()
        {
            Assert.Equal(0.5, AngleConversion.RadiansToRevolutions(Math.PI), 12);
            Assert.Equal(0.0, AngleConversion.RadiansToRevolutions(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => AngleConversion.RadiansToRevolutions(double.NaN));
        }

        /// <summary>
        /// Proves that half a revolution becomes pi radians, the result the fork's RevolutionsToRadians gives.
        /// </summary>
        [Fact]
        public void RevolutionsToRadians_HalfTurn_ReturnsPi()
        {
            Assert.Equal(Math.PI, AngleConversion.RevolutionsToRadians(0.5), 12);
            Assert.Equal(0.0, AngleConversion.RevolutionsToRadians(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => AngleConversion.RevolutionsToRadians(double.NaN));
        }

        /// <summary>
        /// Proves that 200 gradians become 180 degrees, the result the fork's GradiansToDegrees gives.
        /// </summary>
        [Fact]
        public void GradiansToDegrees_HalfTurn_Returns180()
        {
            Assert.Equal(180.0, AngleConversion.GradiansToDegrees(200), 12);
            Assert.Equal(0.0, AngleConversion.GradiansToDegrees(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => AngleConversion.GradiansToDegrees(double.NaN));
        }

        /// <summary>
        /// Proves that 200 gradians become pi radians, the result the fork's GradiansToRadians gives.
        /// </summary>
        [Fact]
        public void GradiansToRadians_HalfTurn_ReturnsPi()
        {
            Assert.Equal(Math.PI, AngleConversion.GradiansToRadians(200), 12);
            Assert.Equal(0.0, AngleConversion.GradiansToRadians(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => AngleConversion.GradiansToRadians(double.NaN));
        }

        /// <summary>
        /// Proves that pi radians become 200 gradians, the result the fork's RadiansToGradians gives.
        /// </summary>
        [Fact]
        public void RadiansToGradians_HalfTurn_Returns200()
        {
            Assert.Equal(200.0, AngleConversion.RadiansToGradians(Math.PI), 12);
            Assert.Equal(0.0, AngleConversion.RadiansToGradians(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => AngleConversion.RadiansToGradians(double.NaN));
        }

        /// <summary>
        /// Proves that half a revolution becomes 200 gradians, the result the fork's RevolutionsToGradians gives.
        /// </summary>
        [Fact]
        public void RevolutionsToGradians_HalfTurn_Returns200()
        {
            Assert.Equal(200.0, AngleConversion.RevolutionsToGradians(0.5), 12);
            Assert.Equal(0.0, AngleConversion.RevolutionsToGradians(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => AngleConversion.RevolutionsToGradians(double.NaN));
        }

        /// <summary>
        /// Proves that 200 gradians become half a revolution, the result the fork's GradiansToRevolutions gives.
        /// </summary>
        [Fact]
        public void GradiansToRevolutions_HalfTurn_ReturnsHalf()
        {
            Assert.Equal(0.5, AngleConversion.GradiansToRevolutions(200), 12);
            Assert.Equal(0.0, AngleConversion.GradiansToRevolutions(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => AngleConversion.GradiansToRevolutions(double.NaN));
        }
    }
}
