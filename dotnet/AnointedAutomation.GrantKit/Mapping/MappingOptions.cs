// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.GrantKit.Bank;
using AnointedAutomation.GrantKit.Trimming;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// What a map needs besides its template and its program data: the clock, the age at which a bank answer counts as
    /// stale, and the rule that counts words. Every value is passed by the caller, so the same inputs and the same clock
    /// always give the same report.
    /// </summary>
    public sealed class MappingOptions
    {
        /// <summary>Creates mapping options.</summary>
        /// <param name="clock">The only source of time for the stale check and the map date. Not null.</param>
        /// <param name="staleAfter">The age at which an answer counts as stale. Above zero.</param>
        /// <param name="wordCounting">The rule that counts the words of a limit. Not <see cref="WordCounting.None"/>.</param>
        /// <exception cref="ArgumentNullException">The clock is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The stale age is zero or below.</exception>
        /// <exception cref="ArgumentException">The word-counting rule is <see cref="WordCounting.None"/>.</exception>
        public MappingOptions(IGrantClock clock, TimeSpan staleAfter, WordCounting wordCounting)
        {
            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }
            if (staleAfter <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(staleAfter),
                    "A stale age is above zero.");
            }
            if (wordCounting == WordCounting.None)
            {
                throw new ArgumentException("A map needs a word count rule: Whitespace or Unicode.", nameof(wordCounting));
            }
            Clock = clock;
            this.staleAfter = staleAfter;
            this.wordCounting = wordCounting;
        }

        /// <summary>The only source of time for the stale check and the map date.</summary>
        public IGrantClock Clock { get; }

        /// <summary>The age at which a bank answer counts as stale.</summary>
        public TimeSpan staleAfter { get; }

        /// <summary>The rule that counts the words of a limit.</summary>
        public WordCounting wordCounting { get; }
    }
}
