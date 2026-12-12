// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms.Circular;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for circle arithmetic and for the catalog that names it: every algorithm the library ships is found by
    /// its kebab-case name and wraps its result into the circle.
    /// </summary>
    public class CircularArithmeticTests
    {
        /// <summary>
        /// Proves that adding past the end of a circle wraps to the start, so three hours after 11 on a 12 hour clock is 2.
        /// </summary>
        [Fact]
        public void WrapAdd_WrapsPastTheSize()
        {
            Assert.Equal(2, CircularArithmetic.WrapAdd(11, 3, 12));
        }

        /// <summary>
        /// Proves that a negative step moves backward and wraps below zero to the end of the circle, so one hour before 0
        /// on a 12 hour clock is 11.
        /// </summary>
        [Fact]
        public void WrapAdd_NegativeStep_MovesBackward()
        {
            Assert.Equal(11, CircularArithmetic.WrapAdd(0, -1, 12));
        }

        /// <summary>
        /// Proves that the distance between two points takes the shorter way round, so 11 to 1 on a 12 hour clock is 2 and
        /// not 10.
        /// </summary>
        [Fact]
        public void WrapDistance_TakesTheShortWay()
        {
            Assert.Equal(2, CircularArithmetic.WrapDistance(11, 1, 12));
        }

        /// <summary>
        /// Proves that a circle of no places is refused rather than answered with a position, because zero would divide
        /// by nothing.
        /// </summary>
        [Fact]
        public void WrapAdd_ZeroSize_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CircularArithmetic.WrapAdd(11, 3, 0));
        }

        /// <summary>
        /// Proves that the catalog reads both circle algorithms from the attribute on their methods, in name order, so the
        /// command line can find them by the names the README shows.
        /// </summary>
        [Fact]
        public void Catalog_ListsTheCircleAlgorithmsByName()
        {
            Assert.Equal(2, AlgorithmCatalog.All.Count);
            Assert.Equal("wrap-add", AlgorithmCatalog.All[0].Name);
            Assert.Equal("wrap-distance", AlgorithmCatalog.All[1].Name);
            Assert.Equal(3, AlgorithmCatalog.All[0].Parameters.Count);

            AlgorithmInfo? info;
            Assert.True(AlgorithmCatalog.TryFind("wrap-add", out info));
            Assert.NotNull(info);
            Assert.Equal("wrap-add 11 3 12 => 2", info!.Example);
        }
    }
}
