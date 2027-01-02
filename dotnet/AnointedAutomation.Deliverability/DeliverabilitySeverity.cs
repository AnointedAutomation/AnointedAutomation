// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json;

using static AnointedAutomation.Deliverability.ReportSerialization;

namespace AnointedAutomation.Deliverability
{
    /// <summary>
    /// How much a <see cref="DeliverabilityFinding"/> matters. <see cref="None"/> is the undetermined value (the enum
    /// convention for value 0); a check never reports it.
    /// </summary>
    public enum DeliverabilitySeverity
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>Worth knowing, nothing to fix.</summary>
        Info = 1,

        /// <summary>A real problem that does not stop delivery on its own.</summary>
        Warning = 2,

        /// <summary>The message or campaign will be rejected or treated as spam as it stands.</summary>
        Error = 3
    }
}
