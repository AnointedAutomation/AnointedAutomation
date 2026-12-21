// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Webhooks
{
    /// <summary>
    /// What to do after a try failed: wait and try again, or stop for good.
    /// </summary>
    public enum RetryAction
    {
        /// <summary>Wait <see cref="RetryDecision.Delay"/> and try again.</summary>
        RetryAfter,

        /// <summary>Stop trying; the delivery will not be delivered by this policy.</summary>
        GiveUp,
    }

    /// <summary>
    /// The immutable answer of <see cref="RetryPlanner.Plan"/>: the action to take, the wait when there is one, and a
    /// short reason a caller can log or show.
    /// </summary>
    public sealed class RetryDecision
    {
        /// <summary>
        /// Creates a decision and checks that it is consistent: a retry carries a delay, a give-up does not.
        /// </summary>
        /// <param name="action">What to do.</param>
        /// <param name="delay">How long to wait before the next try, or null when giving up.</param>
        /// <param name="reason">Why this decision: <c>transient</c>, <c>permanent</c> or <c>exhausted</c> from
        /// <see cref="RetryPlanner.Plan"/>, or the caller's own word.</param>
        /// <exception cref="ArgumentNullException"><paramref name="reason"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="reason"/> is blank, a retry has no delay, a give-up
        /// has one, or <paramref name="action"/> is not a <see cref="RetryAction"/>.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="delay"/> is negative.</exception>
        public RetryDecision(RetryAction action, TimeSpan? delay, string reason)
        {
            ArgumentNullException.ThrowIfNull(reason);
            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new ArgumentException("A decision needs a reason.", nameof(reason));
            }

            if (action == RetryAction.RetryAfter)
            {
                if (!delay.HasValue)
                {
                    throw new ArgumentException("A retry needs a delay.", nameof(delay));
                }

                if (delay.Value < TimeSpan.Zero)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(delay),
                        "A delay cannot be negative, but it is " + delay.Value + ".");
                }
            }
            else if (action == RetryAction.GiveUp)
            {
                if (delay.HasValue)
                {
                    throw new ArgumentException("A give-up has no delay.", nameof(delay));
                }
            }
            else
            {
                throw new ArgumentOutOfRangeException(
                    nameof(action),
                    "The action must be RetryAfter or GiveUp, but it is " + action + ".");
            }

            Action = action;
            Delay = delay;
            Reason = reason;
        }

        /// <summary>Gets what to do next.</summary>
        public RetryAction Action { get; }

        /// <summary>Gets how long to wait before the next try, or null when giving up.</summary>
        public TimeSpan? Delay { get; }

        /// <summary>Gets why this decision was made.</summary>
        public string Reason { get; }
    }
}
