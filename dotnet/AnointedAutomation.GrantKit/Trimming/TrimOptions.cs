// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.GrantKit.Templates;

namespace AnointedAutomation.GrantKit.Trimming
{
    /// <summary>How a trim counts the text it keeps: the limit and the word-counting rule. Immutable.</summary>
    public sealed class TrimOptions
    {
        /// <summary>Creates trim options.</summary>
        /// <param name="limit">The limit to fit.</param>
        /// <param name="wordCounting">Whitespace or Unicode; not <see cref="WordCounting.None"/>.</param>
        /// <exception cref="ArgumentNullException">The limit is null.</exception>
        /// <exception cref="ArgumentException">The counting rule is <see cref="WordCounting.None"/>.</exception>
        public TrimOptions(Limit limit, WordCounting wordCounting)
        {
            if (limit == null)
            {
                throw new ArgumentNullException(nameof(limit));
            }
            if (wordCounting == WordCounting.None)
            {
                throw new ArgumentException("A trim needs a word count rule: Whitespace or Unicode.", nameof(wordCounting));
            }
            Limit = limit;
            this.wordCounting = wordCounting;
        }

        /// <summary>The limit to fit.</summary>
        public Limit Limit { get; }

        /// <summary>The rule that counts words beyond the field's <see cref="Templates.LimitUnit"/> characters.</summary>
        public WordCounting wordCounting { get; }
    }
}
