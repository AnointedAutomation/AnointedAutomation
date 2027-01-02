// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Webhooks
{
    /// <summary>
    /// What to do after a try failed: wait and try again, or stop for good.
    /// </summary>
    public enum RetryAction
    {
        /// <summary>Wait <see cref="RetryDecision.Delay"/> and try again.</summary>
        RetryAfter,

        /// <summary>Stop trying; the delivery will not be delivered by this policy.</summary>
        GiveUp,
    }
}
