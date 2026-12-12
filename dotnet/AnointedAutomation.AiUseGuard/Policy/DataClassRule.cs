// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.AiUseGuard.Policy
{
    /// <summary>What an organization allows with one data class: nothing decided, allowed in a prompt, or forbidden.</summary>
    public enum DataClassRule
    {
        /// <summary>The organization has not decided. Value 0; <see cref="PolicyOptions"/> refuses it, so a policy has no undecided class.</summary>
        Unknown = 0,

        /// <summary>The data may be entered into a prompt.</summary>
        Allowed = 1,

        /// <summary>The data never goes into a prompt.</summary>
        Forbidden = 2
    }
}
