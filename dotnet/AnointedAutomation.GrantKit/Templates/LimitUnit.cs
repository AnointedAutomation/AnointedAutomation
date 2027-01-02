// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.GrantKit.Templates
{
    /// <summary>The unit of a template field limit.</summary>
    public enum LimitUnit
    {
        /// <summary>Not determined; a <see cref="Limit"/> rejects it.</summary>
        None = 0,

        /// <summary>A word limit.</summary>
        Words = 1,

        /// <summary>A character limit.</summary>
        Characters = 2,
    }
}
