// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.GrantKit.Templates
{
    /// <summary>The unit a report field's limit is counted in. <see cref="None"/> is the undetermined value: a field
    /// with a limit always names its unit, and a field with no limit uses <see cref="None"/>.</summary>
    public enum LimitUnit
    {
        /// <summary>No limit, or not determined.</summary>
        None = 0,

        /// <summary>The limit counts characters.</summary>
        Characters = 1,

        /// <summary>The limit counts words, where a word is a run of non-whitespace.</summary>
        Words = 2
    }
}
