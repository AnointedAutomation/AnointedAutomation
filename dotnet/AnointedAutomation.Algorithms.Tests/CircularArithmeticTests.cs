// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Numerics;
using AnointedAutomation.Algorithms.Circular;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for circle arithmetic: adding and measuring on a circle wraps the result into the circle, extreme
    /// longs never overflow, and a circle of no places is refused.
    /// </summary>
    public class CircularArithmeticTests
    {
        /// <summary>
        /// Proves that adding past the end of a circle wraps to the start, so three hours after 11 on a 12 hour clock is 2.
        /// </summary>
        [Fact]
        public void WrapAdd_ClockElevenPlusThree_ReturnsTwo()
        {
            Assert.Equal(2, CircularArithmetic.WrapAdd(11, 3, 12));
        }

        /// <summary>
        /// Proves that a step of exactly one full circle lands where it started, so adding 12 to 12 on a 12 hour clock
        /// is 0.
        /// </summary>
        [Fact]
        public void WrapAdd_ExactMultiple_ReturnsZero()
        {
            Assert.Equal(0, CircularArithmetic.WrapAdd(12, 12, 12));
        }

        /// <summary>
        /// Proves that the largest and smallest longs wrap correctly instead of overflowing, checked against
        /// <see cref="BigInteger"/> as the reference.
        /// </summary>
        [Fact]
        public void WrapAdd_LongExtremes_DoesNotOverflow()
        {
            Assert.Equal(ReferenceWrapAdd(long.MaxValue, long.MaxValue, 7), CircularArithmetic.WrapAdd(long.MaxValue, long.MaxValue, 7));
            Assert.Equal(ReferenceWrapAdd(long.MinValue, -1, 7), CircularArithmetic.WrapAdd(long.MinValue, -1, 7));
        }

        /// <summary>
        /// Proves that a negative step moves backward and wraps below zero to the end of the circle, so three hours
        /// before 1 on a 12 hour clock is 10.
        /// </summary>
        [Fact]
        public void WrapAdd_NegativeStep_WrapsBackward()
        {
            Assert.Equal(10, CircularArithmetic.WrapAdd(1, -3, 12));
        }

        /// <summary>
        /// Proves that a circle of no places, or one with a negative size, is refused rather than answered with a
        /// position, because zero would divide by nothing.
        /// </summary>
        /// <param name="size">The size the method must refuse.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void WrapAdd_SizeZeroOrNegative_Throws(long size)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CircularArithmetic.WrapAdd(11, 3, size));
        }

        /// <summary>
        /// Proves that the distance between two points takes the shorter way round, so 11 to 1 on a 12 hour clock is 2
        /// and not 10.
        /// </summary>
        [Fact]
        public void WrapDistance_ElevenToOne_ReturnsTwo()
        {
            Assert.Equal(2, CircularArithmetic.WrapDistance(11, 1, 12));
        }

        /// <summary>
        /// Proves that a start of <see cref="long.MinValue"/> does not overflow when it is negated, checked against
        /// <see cref="BigInteger"/> as the reference.
        /// </summary>
        [Fact]
        public void WrapDistance_LongMinValueFrom_DoesNotOverflow()
        {
            Assert.Equal(ReferenceWrapDistance(long.MinValue, 0, 7), CircularArithmetic.WrapDistance(long.MinValue, 0, 7));
            Assert.Equal(ReferenceWrapDistance(long.MinValue, long.MaxValue, 7), CircularArithmetic.WrapDistance(long.MinValue, long.MaxValue, 7));
        }

        /// <summary>
        /// Proves that two points across the circle are half a circle apart, so 0 to 6 on a 12 hour clock is 6.
        /// </summary>
        [Fact]
        public void WrapDistance_Opposite_ReturnsHalf()
        {
            Assert.Equal(6, CircularArithmetic.WrapDistance(0, 6, 12));
        }

        /// <summary>
        /// Proves that the distance from a point to itself is zero, because a caller at the same place moves nowhere.
        /// </summary>
        [Fact]
        public void WrapDistance_SamePoint_ReturnsZero()
        {
            Assert.Equal(0, CircularArithmetic.WrapDistance(5, 5, 12));
        }

        /// <summary>
        /// Computes the answer on a circle with <see cref="BigInteger"/>, so a test can compare the method against a
        /// type that cannot overflow.
        /// </summary>
        /// <param name="value">The starting point.</param>
        /// <param name="step">The amount to move.</param>
        /// <param name="size">How many positions the circle has.</param>
        /// <returns>The point in [0, size).</returns>
        private static long ReferenceWrapAdd(long value, long step, long size)
        {
            BigInteger remainder = ((BigInteger)value + step) % size;
            if (remainder < 0)
            {
                remainder += size;
            }

            return (long)remainder;
        }

        /// <summary>
        /// Computes the shortest distance on a circle with <see cref="BigInteger"/>.
        /// </summary>
        /// <param name="from">The starting point.</param>
        /// <param name="to">The other point.</param>
        /// <param name="size">How many positions the circle has.</param>
        /// <returns>The shortest number of steps.</returns>
        private static long ReferenceWrapDistance(long from, long to, long size)
        {
            BigInteger forward = ((BigInteger)to - from) % size;
            if (forward < 0)
            {
                forward += size;
            }

            BigInteger backward = size - forward;
            return (long)BigInteger.Min(forward, backward);
        }
    }
}
