// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms.Circular;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for circle arithmetic: adding and measuring on a circle wraps the result into the circle, and a circle of
    /// no places is refused.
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
    }
}
