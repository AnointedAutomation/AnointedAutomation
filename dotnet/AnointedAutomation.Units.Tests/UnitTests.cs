// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Units;
using Xunit;

namespace AnointedAutomation.Units.Tests
{
    /// <summary>Tests for unit definitions and unit arithmetic.</summary>
    public class UnitTests
    {
        /// <summary>
        /// Proves that constructing a unit with a blank symbol throws ArgumentException.
        /// </summary>
        [Fact]
        public void Ctor_BlankSymbol_Throws()
        {
            Assert.Throws<ArgumentException>(() => new Unit("   ", Dimension.Length, 1.0, 0.0, TemperatureKind.None));
        }

        /// <summary>
        /// Proves that constructing a unit with a zero scale throws ArgumentOutOfRangeException.
        /// </summary>
        [Fact]
        public void Ctor_ZeroScale_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Unit("m", Dimension.Length, 0.0, 0.0, TemperatureKind.None));
        }
    }
}
