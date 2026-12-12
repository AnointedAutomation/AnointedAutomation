// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Deliverability.Readiness
{
    /// <summary>
    /// How much mail the sender sends a day, which decides the bulk-sender requirements. <see cref="None"/> is the
    /// undetermined value (the enum convention for value 0) and <see cref="SenderProfile"/> rejects it: the caller
    /// states the volume, and the library never infers it from a record.
    /// </summary>
    public enum SenderVolume
    {
        /// <summary>Not determined. A sender profile rejects it.</summary>
        None = 0,

        /// <summary>
        /// 5,000 or more messages a day to Gmail, the threshold in the Google sender guidelines, or a volume the caller
        /// treats as bulk.
        /// </summary>
        Bulk = 1,

        /// <summary>Under 5,000 messages a day to Gmail, so the bulk-only requirements do not apply.</summary>
        NonBulk = 2
    }
}
