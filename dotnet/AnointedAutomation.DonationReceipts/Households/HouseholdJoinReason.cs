// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DonationReceipts
{
    /// <summary>
    /// Why a donor belongs to a <see cref="Household"/>. The values are reported per member so staff can see what
    /// joined a household, and each donor keeps the reason of the first pass that joined it.
    /// <see cref="None"/> is the undetermined value (the enum convention for value 0); a member never reports it.
    /// </summary>
    public enum HouseholdJoinReason
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>The donor is the household's primary donor.</summary>
        Primary = 1,

        /// <summary>The donor carries the same explicit household id as another donor.</summary>
        HouseholdId = 2,

        /// <summary>The donor shares an email address with another donor.</summary>
        SharedEmail = 3,

        /// <summary>The donor has the same normalized postal address and family name as another donor.</summary>
        AddressAndFamilyName = 4
    }
}
