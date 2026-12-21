// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms.Timing;
using Xunit;

namespace AnointedAutomation.Algorithms.Tests
{
    /// <summary>
    /// Unit tests for the capped exponential backoff: the wait doubles from try to try, stops at the ceiling instead
    /// of overflowing, and an input with no answer is refused.
    /// </summary>
    public class BackoffTests
    {
        /// <summary>
        /// Proves that the wait doubles with each failed try and then holds at the ceiling: 10, 20, 40, 80, 100 for a
        /// base of 10 ticks and a ceiling of 100, so a retry schedule grows but never passes its limit.
        /// </summary>
        [Fact]
        public void CappedExponentialTicks_Doubles_ThenCaps()
        {
            Assert.Equal(10, Backoff.CappedExponentialTicks(10, 100, 1));
            Assert.Equal(20, Backoff.CappedExponentialTicks(10, 100, 2));
            Assert.Equal(40, Backoff.CappedExponentialTicks(10, 100, 3));
            Assert.Equal(80, Backoff.CappedExponentialTicks(10, 100, 4));
            Assert.Equal(100, Backoff.CappedExponentialTicks(10, 100, 5));
            Assert.Equal(100, Backoff.CappedExponentialTicks(10, 100, 6));
        }

        /// <summary>
        /// Proves that an attempt too large to shift returns the ceiling rather than a wrapped or negative wait, so a
        /// long-lived retry loop never schedules a delay in the past.
        /// </summary>
        [Fact]
        public void CappedExponentialTicks_HugeAttempt_ReturnsMaxNoOverflow()
        {
            Assert.Equal(100, Backoff.CappedExponentialTicks(10, 100, int.MaxValue));
            Assert.Equal(1, Backoff.CappedExponentialTicks(1, 1, int.MaxValue));
            Assert.True(Backoff.CappedExponentialTicks(1, long.MaxValue, 62) > 0);
        }

        /// <summary>
        /// Proves that a base without a size, a ceiling below the base and an attempt below one are refused where they
        /// are typed, because none of them names a wait a caller could schedule.
        /// </summary>
        [Fact]
        public void CappedExponentialTicks_InvalidInput_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Backoff.CappedExponentialTicks(0, 100, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Backoff.CappedExponentialTicks(-1, 100, 1));
            Assert.Throws<ArgumentException>(() => Backoff.CappedExponentialTicks(100, 10, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Backoff.CappedExponentialTicks(10, 100, 0));
        }
    }
}
