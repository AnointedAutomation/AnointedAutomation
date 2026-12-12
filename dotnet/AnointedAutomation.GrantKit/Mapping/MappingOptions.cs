// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.GrantKit.Trimming;

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// The three tunables one mapping run needs: the one time source, how old an answer may be and how words are
    /// counted. There is no default constructor, so a caller never runs with a value it did not choose.
    /// </summary>
    public sealed class MappingOptions
    {
        /// <summary>Creates the options for one run.</summary>
        /// <param name="Clock">The one time source, used to tell whether an answer is stale. Not null.</param>
        /// <param name="StaleAfter">How old an answer may be before it is stale. Positive.</param>
        /// <param name="wordCounting">How to count words against a limit. <see cref="WordCounting.None"/> is rejected.</param>
        /// <exception cref="ArgumentNullException"><paramref name="Clock"/> is null.</exception>
        /// <exception cref="ArgumentException">
        /// <paramref name="StaleAfter"/> is not positive, or <paramref name="wordCounting"/> is None.
        /// </exception>
        public MappingOptions(IGrantClock Clock, TimeSpan StaleAfter, WordCounting wordCounting)
        {
            if (Clock == null)
            {
                throw new ArgumentNullException(nameof(Clock));
            }
            if (StaleAfter <= TimeSpan.Zero)
            {
                throw new ArgumentException(
                    "The stale answer window must be positive, not " + StaleAfter.ToString() + ".",
                    nameof(StaleAfter));
            }
            if (wordCounting == WordCounting.Whitespace || wordCounting == WordCounting.Unicode)
            {
                this.wordCounting = wordCounting;
            }
            else
            {
                throw new ArgumentException(
                    "Mapping needs a word counting mode other than None, not " + wordCounting + ".",
                    nameof(wordCounting));
            }

            this.Clock = Clock;
            this.StaleAfter = StaleAfter;
            this.wordCounting = wordCounting;
        }

        /// <summary>The one time source.</summary>
        public IGrantClock Clock { get; }

        /// <summary>How old an answer may be before it is stale.</summary>
        public TimeSpan StaleAfter { get; }

        /// <summary>How to count words against a limit.</summary>
        public WordCounting wordCounting { get; }
    }
}
