// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Statistics.Tests
{
    /// <summary>
    /// Unit tests for the binomial distribution: the hand-checked values for ten fair trials, the boundary
    /// probabilities at p = 0 and p = 1, and invalid constructor parameters.
    /// </summary>
    public class BinomialDistributionTests
    {
        /// <summary>
        /// Proves that ten fair trials give a CDF of 0.623046875 at five successes, the sum of the PMF from 0 to 5.
        /// </summary>
        [Fact]
        public void Cdf_Ten_Half_Five()
        {
            BinomialDistribution distribution = new BinomialDistribution(10, 0.5);
            AssertRelative(0.623046875, distribution.Cdf(5), 1e-12);
        }

        /// <summary>
        /// Proves that a negative trial count or a probability that is NaN or outside [0, 1] is refused at
        /// construction with ArgumentOutOfRangeException.
        /// </summary>
        /// <param name="trials">The trial count.</param>
        /// <param name="probability">The success probability.</param>
        [Theory]
        [InlineData(-1, 0.5)]
        [InlineData(5, -0.1)]
        [InlineData(5, 1.1)]
        [InlineData(5, double.NaN)]
        public void Ctor_InvalidParameters_Throw(int trials, double probability)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BinomialDistribution(trials, probability));
        }

        /// <summary>
        /// Proves the boundary probabilities: p = 0 always gives 0 successes, p = 1 always gives all successes, a
        /// success count outside [0, n] has probability 0, and Cdf(n) is 1.
        /// </summary>
        [Fact]
        public void Edges_PZeroAndPOne()
        {
            BinomialDistribution never = new BinomialDistribution(4, 0.0);
            Assert.Equal(1.0, never.Pmf(0));
            Assert.Equal(0.0, never.Pmf(1));
            Assert.Equal(0.0, never.Pmf(-1));
            Assert.Equal(0.0, never.Pmf(5));
            Assert.Equal(0.0, never.Cdf(-1));
            Assert.Equal(1.0, never.Cdf(0));
            Assert.Equal(1.0, never.Cdf(4));

            BinomialDistribution always = new BinomialDistribution(4, 1.0);
            Assert.Equal(1.0, always.Pmf(4));
            Assert.Equal(0.0, always.Pmf(3));
            Assert.Equal(0.0, always.Pmf(-1));
            Assert.Equal(0.0, always.Pmf(5));
            Assert.Equal(0.0, always.Cdf(3));
            Assert.Equal(1.0, always.Cdf(4));
        }

        /// <summary>
        /// Proves that ten fair trials give a PMF of 0.24609375 at five successes, the value C(10, 5) / 2^10.
        /// </summary>
        [Fact]
        public void Pmf_Ten_Half_Five()
        {
            BinomialDistribution distribution = new BinomialDistribution(10, 0.5);
            AssertRelative(0.24609375, distribution.Pmf(5), 1e-12);
        }

        private static void AssertRelative(double expected, double actual, double tolerance)
        {
            double difference = Math.Abs(actual - expected);
            double scale = Math.Max(Math.Abs(expected), Math.Abs(actual));
            Assert.True(difference <= tolerance * scale, "Expected " + expected + " but got " + actual + ".");
        }
    }
}
