// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.GrantKit.Trimming
{
    /// <summary>How <see cref="WordCounter"/> splits text into words.</summary>
    public enum WordCounting
    {
        /// <summary>Not determined; <see cref="WordCounter.Count"/> rejects it.</summary>
        None = 0,

        /// <summary>A word is a run of characters that are not whitespace.</summary>
        Whitespace = 1,

        /// <summary>A word is a run of characters that are not whitespace or Unicode punctuation, except a hyphen and an apostrophe.</summary>
        Unicode = 2,
    }
}
