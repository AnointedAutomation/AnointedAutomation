// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Webhooks
{

    /// <summary>
    /// What intake decided about one delivery.
    /// </summary>
    public enum IntakeOutcome
    {
        /// <summary>The envelope is complete and the payload authenticated; the delivery may be processed.</summary>
        Accepted,

        /// <summary>At least one problem was found; the delivery must not be processed.</summary>
        Rejected,
    }
}
