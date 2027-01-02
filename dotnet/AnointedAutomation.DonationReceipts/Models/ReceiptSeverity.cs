// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DonationReceipts
{
    /// <summary>
    /// How much a <see cref="ReceiptFinding"/> matters. <see cref="None"/> is the undetermined value (the enum
    /// convention for value 0); it is never produced by a rule.
    /// </summary>
    public enum ReceiptSeverity
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>Worth knowing, nothing to fix.</summary>
        Info = 1,

        /// <summary>A real problem that does not void the acknowledgment.</summary>
        Warning = 2,

        /// <summary>The acknowledgment cannot be issued correctly as it stands.</summary>
        Error = 3
    }
}
