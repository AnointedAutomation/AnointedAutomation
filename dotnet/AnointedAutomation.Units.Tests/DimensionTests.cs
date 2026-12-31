// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Units;
using Xunit;

namespace AnointedAutomation.Units.Tests
{
    /// <summary>Tests for physical dimensions.</summary>
    public class DimensionTests
    {
        /// <summary>
        /// Proves that dividing dimensions whose exponent difference overflows an sbyte throws OverflowException.
        /// </summary>
        [Fact]
        public void Divide_ExponentOverflow_Throws()
        {
            Dimension high = new Dimension(100, 0, 0, 0);
            Dimension low = new Dimension(-100, 0, 0, 0);
            Assert.Throws<OverflowException>(() => high / low);
        }

        /// <summary>
        /// Proves that dividing length by time subtracts the time exponent and multiplying back restores length.
        /// </summary>
        [Fact]
        public void Divide_LengthByTime_SubtractsExponents()
        {
            Dimension velocity = Dimension.Length / Dimension.Time;
            Assert.Equal(new Dimension(1, 0, -1, 0), velocity);
            Assert.Equal(Dimension.Length, velocity * Dimension.Time);
        }

        /// <summary>
        /// Proves that multiplying dimensions whose exponent sum overflows an sbyte throws OverflowException.
        /// </summary>
        [Fact]
        public void Multiply_ExponentOverflow_Throws()
        {
            Dimension high = new Dimension(100, 0, 0, 0);
            Assert.Throws<OverflowException>(() => high * high);
        }
    }
}
