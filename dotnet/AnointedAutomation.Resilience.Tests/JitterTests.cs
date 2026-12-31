// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Resilience.Tests
{
    /// <summary>
    /// Tests for the built-in jitter implementations: range bounds, unchanged delay and invalid inputs.
    /// </summary>
    public class JitterTests
    {
        /// <summary>
        /// Proves that full jitter refuses a null random generator.
        /// </summary>
        [Fact]
        public void FullJitter_NullRandom_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new FullJitter(null!));
        }

        /// <summary>
        /// Proves that full jitter stays within [0, delay] for a zero delay and for ordinary delays.
        /// </summary>
        [Fact]
        public void FullJitter_ResultWithinDelay()
        {
            FullJitter jitter = new FullJitter(new Random(42));
            long[] ticks = new long[] { 0, 1, 50, 1000 };

            foreach (long value in ticks)
            {
                TimeSpan delay = TimeSpan.FromTicks(value);
                TimeSpan result = jitter.Apply(delay);

                Assert.True(result >= TimeSpan.Zero, "The jitter result must not be negative.");
                Assert.True(result <= delay, "The jitter result must not be above the delay.");
                if (value == 0)
                {
                    Assert.Equal(TimeSpan.Zero, result);
                }
            }
        }

        /// <summary>
        /// Proves that both built-in jitter types refuse a negative delay.
        /// </summary>
        [Fact]
        public void Jitter_NegativeDelay_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new FullJitter(new Random(1)).Apply(TimeSpan.FromMilliseconds(-1)));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new NoJitter().Apply(TimeSpan.FromMilliseconds(-1)));
        }

        /// <summary>
        /// Proves that no jitter returns the computed delay unchanged.
        /// </summary>
        [Fact]
        public void NoJitter_ReturnsInput()
        {
            TimeSpan delay = TimeSpan.FromMilliseconds(250);

            Assert.Equal(delay, new NoJitter().Apply(delay));
        }
    }
}
