// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.AdGrantsCompliance
{

    /// <summary>
    /// How well the policy page confirms a rule. <see cref="Unknown"/> is the undetermined value (the enum convention
    /// for value 0). A rule whose wording the current policy pages do not fully state is
    /// <see cref="Unconfirmed"/>, so a user is never told something false.
    /// </summary>
    public enum FindingConfidence
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,

        /// <summary>The policy pages fetched on the verified date state the rule.</summary>
        Confirmed = 1,

        /// <summary>A second-hand source or a conflict in the policy pages mentions the rule.</summary>
        Unconfirmed = 2
    }
}
