// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.A11yAudit
{

    /// <summary>
    /// Whether a rule's check failed or needs a person to look. <see cref="None"/> is the undetermined value (the enum
    /// convention for value 0); a finding never carries it.
    /// </summary>
    public enum A11yStatus
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>The rule failed on the page.</summary>
        Failed = 1,

        /// <summary>The rule cannot decide without a person or a browser; the page needs review.</summary>
        NeedsReview = 2
    }
}
