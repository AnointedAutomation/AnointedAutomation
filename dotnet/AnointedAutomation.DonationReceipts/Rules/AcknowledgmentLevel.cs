// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DonationReceipts.Rules
{
    /// <summary>
    /// How much a gift needs a written acknowledgment. <see cref="None"/> is the undetermined value (the enum
    /// convention for value 0); <see cref="AcknowledgmentPolicy"/> never returns it.
    /// </summary>
    public enum AcknowledgmentLevel
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>Not required by the IRS; issuing one is still good practice.</summary>
        Recommended = 1,

        /// <summary>Required by the IRS for the donor to claim the deduction.</summary>
        Required = 2
    }
}
