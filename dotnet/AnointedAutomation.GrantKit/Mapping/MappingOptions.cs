// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.GrantKit.Bank;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// What a map needs besides its template and its program data: the clock that tells how old a bank answer is, and
    /// the age at which an answer counts as stale. The clock is injected, so the same inputs and the same clock always
    /// give the same report.
    /// </summary>
    public sealed class MappingOptions
    {
        /// <summary>Creates options with no stale-answer age, so no answer is ever stale.</summary>
        /// <param name="clock">The only source of time for the stale check.</param>
        /// <exception cref="ArgumentNullException">The clock is null.</exception>
        public MappingOptions(IGrantClock clock)
        {
            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }
            Clock = clock;
        }

        /// <summary>Creates options that report an answer older than an age.</summary>
        /// <param name="clock">The only source of time for the stale check.</param>
        /// <param name="staleAnswerAfter">The age at which an answer counts as stale. Above zero.</param>
        /// <exception cref="ArgumentNullException">The clock is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The age is zero or below.</exception>
        public MappingOptions(IGrantClock clock, TimeSpan staleAnswerAfter)
        {
            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }
            if (staleAnswerAfter <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(staleAnswerAfter),
                    "A stale age is above zero.");
            }
            Clock = clock;
            this.staleAnswerAfter = staleAnswerAfter;
        }

        /// <summary>The only source of time for the stale check.</summary>
        public IGrantClock Clock { get; }

        /// <summary>The age at which an answer counts as stale, or null when no answer is ever stale.</summary>
        public TimeSpan? staleAnswerAfter { get; }
    }
}
