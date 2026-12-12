// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.GrantKit.Bank
{
    /// <summary>
    /// How a tag search combines its tags. <see cref="None"/> is the undetermined value (the enum convention for value
    /// 0); a search rejects it.
    /// </summary>
    public enum TagMatch
    {
        /// <summary>Not determined; a search rejects it.</summary>
        None = 0,

        /// <summary>An answer matches when it has every tag of the search.</summary>
        All = 1,

        /// <summary>An answer matches when it has at least one tag of the search.</summary>
        Any = 2
    }
}
