// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Algorithms.Timing;

namespace AnointedAutomation.Webhooks
{
    /// <summary>
    /// Turns one failed try into the next move: a bounded wait for a transient failure, a give-up for a permanent one
    /// or when the attempts run out. The answer is a value the caller acts on; the package never sleeps and never
    /// reschedules anything itself.
    /// </summary>
    public static class RetryPlanner
    {
        /// <summary>
        /// Plans what happens after try <paramref name="failedAttempt"/> failed. A permanent failure gives up at
        /// once; a transient one gives up when the attempt has reached the policy's limit, and otherwise waits
        /// <c>min(maxDelay, baseDelay * 2^(attempt-1))</c>, the <c>capped-exponential-backoff</c> algorithm, with no
        /// jitter (a caller that wants jitter adds it to the delay).
        /// </summary>
        /// <param name="policy">The schedule to plan against.</param>
        /// <param name="failedAttempt">The one-based number of the try that just failed. At least 1.</param>
        /// <param name="kind">Why the try failed.</param>
        /// <returns>A <see cref="RetryDecision"/> with the action, the delay when there is one and the reason:
        /// <c>transient</c>, <c>permanent</c> or <c>exhausted</c>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="policy"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="failedAttempt"/> is less than 1, or
        /// <paramref name="kind"/> is not a <see cref="FailureKind"/>.</exception>
        public static RetryDecision Plan(RetryPolicy policy, int failedAttempt, FailureKind kind)
        {
            ArgumentNullException.ThrowIfNull(policy);
            if (failedAttempt < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(failedAttempt),
                    "The attempt is one-based, so it must be at least 1, but it is " + failedAttempt + ".");
            }

            if (kind != FailureKind.Transient && kind != FailureKind.Permanent)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(kind),
                    "The failure kind must be Transient or Permanent, but it is " + kind + ".");
            }

            if (kind == FailureKind.Permanent)
            {
                return new RetryDecision(RetryAction.GiveUp, null, "permanent");
            }

            if (failedAttempt >= policy.MaxAttempts)
            {
                return new RetryDecision(RetryAction.GiveUp, null, "exhausted");
            }

            long ticks = Backoff.CappedExponentialTicks(policy.BaseDelay.Ticks, policy.MaxDelay.Ticks, failedAttempt);
            return new RetryDecision(RetryAction.RetryAfter, TimeSpan.FromTicks(ticks), "transient");
        }
    }
}
