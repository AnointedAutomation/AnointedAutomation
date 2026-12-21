// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Webhooks.Tests
{
    /// <summary>
    /// Unit tests for retry planning: a transient failure gets a delay inside the policy's bounds, a permanent
    /// failure stops at once, and a transient failure that has used every attempt stops too.
    /// </summary>
    public class RetryPlannerTests
    {
        /// <summary>
        /// Proves that a transient failure gives up once the failed try has reached the policy's attempt limit, so
        /// the schedule is bounded and never retries past maxAttempts.
        /// </summary>
        [Fact]
        public void Plan_Exhausted_GiveUp()
        {
            RetryPolicy policy = new RetryPolicy(3, TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(1));

            RetryDecision decision = RetryPlanner.Plan(policy, 3, FailureKind.Transient);

            Assert.Equal(RetryAction.GiveUp, decision.Action);
            Assert.Null(decision.Delay);
            Assert.Equal("exhausted", decision.Reason);

            RetryDecision pastLimit = RetryPlanner.Plan(policy, 4, FailureKind.Transient);
            Assert.Equal(RetryAction.GiveUp, pastLimit.Action);
            Assert.Equal("exhausted", pastLimit.Reason);
        }

        /// <summary>
        /// Proves that a missing policy, an attempt below one and a failure kind that is not a FailureKind are
        /// programming errors that throw, rather than a decision the caller could act on.
        /// </summary>
        [Fact]
        public void Plan_InvalidArguments_Throw()
        {
            RetryPolicy policy = new RetryPolicy(3, TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(1));

            Assert.Throws<ArgumentNullException>(() => RetryPlanner.Plan(null!, 1, FailureKind.Transient));
            Assert.Throws<ArgumentOutOfRangeException>(() => RetryPlanner.Plan(policy, 0, FailureKind.Transient));
            Assert.Throws<ArgumentOutOfRangeException>(() => RetryPlanner.Plan(policy, 1, (FailureKind)7));
        }

        /// <summary>
        /// Proves that a permanent failure gives up at once with no delay, because a failure that will not clear by
        /// itself is only made worse by waiting.
        /// </summary>
        [Fact]
        public void Plan_Permanent_GiveUp()
        {
            RetryPolicy policy = new RetryPolicy(5, TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(1));

            RetryDecision decision = RetryPlanner.Plan(policy, 1, FailureKind.Permanent);

            Assert.Equal(RetryAction.GiveUp, decision.Action);
            Assert.Null(decision.Delay);
            Assert.Equal("permanent", decision.Reason);
        }

        /// <summary>
        /// Proves that a transient failure is answered with a delay that grows from the base and never passes the
        /// ceiling, so a caller can schedule the next try without computing anything itself.
        /// </summary>
        [Fact]
        public void Plan_Transient_ReturnsBoundedDelay()
        {
            RetryPolicy policy = new RetryPolicy(5, TimeSpan.FromMilliseconds(100), TimeSpan.FromSeconds(1));

            RetryDecision first = RetryPlanner.Plan(policy, 1, FailureKind.Transient);
            RetryDecision third = RetryPlanner.Plan(policy, 3, FailureKind.Transient);
            RetryDecision last = RetryPlanner.Plan(policy, 4, FailureKind.Transient);

            Assert.Equal(RetryAction.RetryAfter, first.Action);
            Assert.Equal(TimeSpan.FromMilliseconds(100), first.Delay);
            Assert.Equal("transient", first.Reason);

            Assert.Equal(RetryAction.RetryAfter, third.Action);
            Assert.Equal(TimeSpan.FromMilliseconds(400), third.Delay);

            Assert.Equal(RetryAction.RetryAfter, last.Action);
            Assert.NotNull(last.Delay);
            Assert.True(last.Delay.Value >= policy.BaseDelay, "the delay must not fall below the base.");
            Assert.True(last.Delay.Value <= policy.MaxDelay, "the delay must not pass the ceiling.");
        }
    }
}
