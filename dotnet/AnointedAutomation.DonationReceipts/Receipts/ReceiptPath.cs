// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DonationReceipts.Receipts
{
    /// <summary>
    /// Which rule path produced a receipt. <see cref="None"/> is the undetermined value (the enum convention for
    /// value 0); <see cref="ReceiptBuilder"/> never returns it.
    /// </summary>
    public enum ReceiptPath
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>A cash-type gift with no reportable goods or services.</summary>
        Standard = 1,

        /// <summary>A cash-type gift that needs the quid pro quo disclosure.</summary>
        QuidProQuo = 2,

        /// <summary>A gift of property, described but never valued.</summary>
        NonCash = 3
    }
}
