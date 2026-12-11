// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DonationReceipts
{
    /// <summary>
    /// How a gift was given. <see cref="None"/> is the undetermined value (the enum convention for value 0) and is
    /// rejected by <see cref="Gift"/>; Cash, Check, Card and Ach are the cash-type kinds.
    /// </summary>
    public enum GiftKind
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>Cash.</summary>
        Cash = 1,

        /// <summary>A check.</summary>
        Check = 2,

        /// <summary>A card payment.</summary>
        Card = 3,

        /// <summary>An ACH bank transfer.</summary>
        Ach = 4,

        /// <summary>A gift of property rather than money; carries a description and no amount.</summary>
        NonCash = 5
    }
}
