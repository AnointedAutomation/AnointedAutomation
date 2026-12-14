// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DonationReceipts
{
    /// <summary>
    /// One donor in a <see cref="Household"/> together with the reason the resolver joined it.
    /// </summary>
    public sealed class HouseholdMember
    {
        /// <summary>Creates a household member.</summary>
        /// <param name="donor">The donor in the household.</param>
        /// <param name="reason">Why the donor belongs to the household. <see cref="HouseholdJoinReason.None"/> is rejected.</param>
        /// <exception cref="ArgumentNullException"><paramref name="donor"/> is null.</exception>
        /// <exception cref="ArgumentException">The reason is not determined.</exception>
        public HouseholdMember(Donor donor, HouseholdJoinReason reason)
        {
            if (donor == null)
            {
                throw new ArgumentNullException(nameof(donor));
            }
            if (reason == HouseholdJoinReason.None)
            {
                throw new ArgumentException("A household member needs a join reason.", nameof(reason));
            }

            Donor = donor;
            Reason = reason;
        }

        /// <summary>The donor in the household.</summary>
        public Donor Donor { get; }

        /// <summary>Why the donor belongs to the household.</summary>
        public HouseholdJoinReason Reason { get; }
    }
}
