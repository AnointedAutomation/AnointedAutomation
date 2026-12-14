// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DonationReceipts
{
    /// <summary>
    /// What kind of property a non-cash gift is. <see cref="None"/> is the undetermined value (the enum convention for
    /// value 0) and is rejected for a non-cash <see cref="Gift"/>.
    /// </summary>
    public enum NonCashCategory
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>A vehicle.</summary>
        Vehicle = 1,

        /// <summary>Securities.</summary>
        Securities = 2,

        /// <summary>Real or personal property other than a vehicle or securities.</summary>
        Property = 3,

        /// <summary>Property that fits no other category.</summary>
        Other = 4
    }
}
