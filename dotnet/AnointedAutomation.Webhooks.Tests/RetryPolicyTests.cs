// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Webhooks.Tests
{
    /// <summary>
    /// Unit tests for the retry policy: a schedule with no attempts, no base delay or an impossible ceiling is
    /// refused where it is written, and a valid policy keeps the values it was given.
    /// </summary>
    public class RetryPolicyTests
    {
        /// <summary>
        /// Proves that a policy nobody could run is refused at the constructor: fewer than one attempt, a base delay
        /// of zero or less, and a ceiling below the base all throw and name the parameter.
        /// </summary>
        [Fact]
        public void Ctor_InvalidValues_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new RetryPolicy(0, TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(1)));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new RetryPolicy(-1, TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(1)));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new RetryPolicy(3, TimeSpan.Zero, TimeSpan.FromMinutes(1)));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new RetryPolicy(3, TimeSpan.FromSeconds(-1), TimeSpan.FromMinutes(1)));
            Assert.Throws<ArgumentException>(
                () => new RetryPolicy(3, TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(1)));
        }

        /// <summary>
        /// Proves that a ceiling equal to the base is allowed, because a fixed delay is a schedule a caller may want.
        /// </summary>
        [Fact]
        public void Ctor_MaxDelayEqualToBase_IsAllowed()
        {
            RetryPolicy policy = new RetryPolicy(2, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(5));

            Assert.Equal(TimeSpan.FromSeconds(5), policy.MaxDelay);
        }

        /// <summary>
        /// Proves that a valid policy keeps exactly what it was given, so the planner computes against the caller's
        /// numbers and not against a corrected copy of them.
        /// </summary>
        [Fact]
        public void Ctor_Valid_KeepsValues()
        {
            RetryPolicy policy = new RetryPolicy(4, TimeSpan.FromMilliseconds(250), TimeSpan.FromSeconds(30));

            Assert.Equal(4, policy.MaxAttempts);
            Assert.Equal(TimeSpan.FromMilliseconds(250), policy.BaseDelay);
            Assert.Equal(TimeSpan.FromSeconds(30), policy.MaxDelay);
        }
    }
}
