// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Webhooks
{

    /// <summary>
    /// How a delivery relates to what the caller has already seen.
    /// </summary>
    public enum DeliveryFreshness
    {
        /// <summary>No receipt exists for this identity; the delivery is seen for the first time.</summary>
        New,

        /// <summary>The caller already recorded this identity; the delivery is a replay.</summary>
        Duplicate,

        /// <summary>The provider sent it longer ago than the replay window allows.</summary>
        Expired,
    }
}
