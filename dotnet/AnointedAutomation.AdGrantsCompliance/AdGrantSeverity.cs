// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.AdGrantsCompliance
{
    /// <summary>
    /// How much a finding matters. <see cref="None"/> is the undetermined value (the enum convention for value 0); a
    /// rule never produces it.
    /// </summary>
    public enum AdGrantSeverity
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>Worth knowing, nothing to fix.</summary>
        Info = 1,

        /// <summary>A likely policy problem, or one the policy wording does not fully confirm.</summary>
        Warning = 2,

        /// <summary>A policy breach that can suspend or deactivate the account.</summary>
        Error = 3
    }
}
