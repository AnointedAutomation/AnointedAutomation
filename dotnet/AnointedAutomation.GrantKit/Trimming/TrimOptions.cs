// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.GrantKit.Templates;

namespace AnointedAutomation.GrantKit.Trimming
{
    /// <summary>
    /// How one answer is trimmed: the funder limit and the word counting rule. Character limits count grapheme
    /// clusters (<see cref="System.Globalization.StringInfo.LengthInTextElements"/>); word limits count with
    /// <see cref="WordCounter"/> in the mode given here, so the trimmer, the mapper and the renderers agree.
    /// </summary>
    public sealed class TrimOptions
    {
        /// <summary>Creates the options for one trim.</summary>
        /// <param name="Limit">The funder limit. Not null.</param>
        /// <param name="wordCounting">How to count words. <see cref="WordCounting.None"/> is rejected.</param>
        /// <exception cref="ArgumentNullException"><paramref name="Limit"/> is null.</exception>
        /// <exception cref="ArgumentException">The counting mode is None or unknown.</exception>
        public TrimOptions(Limit Limit, WordCounting wordCounting)
        {
            if (Limit == null)
            {
                throw new ArgumentNullException(nameof(Limit));
            }
            if (wordCounting == WordCounting.Whitespace)
            {
                this.wordCounting = wordCounting;
            }
            else if (wordCounting == WordCounting.Unicode)
            {
                this.wordCounting = wordCounting;
            }
            else
            {
                throw new ArgumentException(
                    "Trimming needs a word counting mode other than None, not " + wordCounting + ".",
                    nameof(wordCounting));
            }
            this.Limit = Limit;
        }

        /// <summary>The funder limit.</summary>
        public Limit Limit { get; }

        /// <summary>How to count words when the limit is in words.</summary>
        public WordCounting wordCounting { get; }
    }
}
