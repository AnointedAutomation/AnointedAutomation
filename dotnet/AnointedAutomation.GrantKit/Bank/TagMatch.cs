// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.GrantKit.Bank
{
    /// <summary>How <see cref="AnswerBank.FindByTags"/> compares an answer's tags with the ones asked for.</summary>
    public enum TagMatch
    {
        /// <summary>Not determined; <see cref="AnswerBank.FindByTags"/> rejects it.</summary>
        None = 0,

        /// <summary>An answer matches when it carries at least one of the tags.</summary>
        Any = 1,

        /// <summary>An answer matches when it carries every tag.</summary>
        All = 2,
    }
}
