// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-10-03 Jesus is King ✝️
// Stewarded by Alexander Fields

using Xunit;
using AnointedAutomation.Concepts;

namespace AnointedAutomation.Concepts.Tests
{
    public class TriadTests
    {
        [Fact]
        public void Exists_RequiresAllThree()
        {
            // The null is deliberate: the test proves the non-nullable parameter rejects it. A dynamic local
            // carries it to the call without a null literal.
            dynamic? nullArg = null;
            object member = new object();
            Assert.True(Triad.Exists(member, member, member));
            Assert.False(Triad.Exists(nullArg, member, member));
            Assert.False(Triad.Exists(member, nullArg, member));
            Assert.False(Triad.Exists(member, member, nullArg));
        }

        [Theory]
        [InlineData(0.0, 1.0, 1.0)]
        [InlineData(1.0, 0.0, 1.0)]
        [InlineData(1.0, 1.0, 0.0)]
        public void Product_AnyFactorZero_CollapsesToZero(double a, double b, double c)
        {
            Assert.Equal(0.0, Triad.Product(a, b, c));
        }

        [Fact]
        public void Product_MultipliesAndClamps()
        {
            Assert.Equal(1.0, Triad.Product(1.0, 1.0, 1.0));
            Assert.Equal(0.25, Triad.Product(0.5, 0.5, 1.0));
            Assert.Equal(1.0, Triad.Product(2.0, 1.0, 1.0));
            Assert.Equal(0.0, Triad.Product(-1.0, 1.0, 1.0));
        }
    }
}
