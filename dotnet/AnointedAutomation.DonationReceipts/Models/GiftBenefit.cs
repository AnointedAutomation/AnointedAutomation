// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DonationReceipts
{
    /// <summary>
    /// Something the donor received in return for a gift (a dinner, a book, an auction item). Later rules use it for
    /// the quid pro quo disclosure of IRS Publication 1771; this package only carries the data.
    /// </summary>
    public sealed class GiftBenefit
    {
        /// <summary>Creates a benefit.</summary>
        /// <param name="description">What the donor received.</param>
        /// <param name="fairMarketValueMinor">Fair market value in minor units, when it is known.</param>
        /// <param name="isInsubstantial">True when the benefit is insubstantial, so no disclosure is needed.</param>
        public GiftBenefit(string description, long? fairMarketValueMinor, bool isInsubstantial)
        {
            Description = description;
            FairMarketValueMinor = fairMarketValueMinor;
            IsInsubstantial = isInsubstantial;
        }

        /// <summary>What the donor received.</summary>
        public string Description { get; }

        /// <summary>Fair market value in minor units, when it is known.</summary>
        public long? FairMarketValueMinor { get; }

        /// <summary>True when the benefit is insubstantial, so no disclosure is needed.</summary>
        public bool IsInsubstantial { get; }
    }
}
