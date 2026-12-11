// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DonationReceipts
{
    /// <summary>
    /// Something the donor received in return for a gift (a dinner, a book, an auction item). The receipt rules use it
    /// for the goods-or-services statement and the quid pro quo disclosure of IRS Publication 1771; this package
    /// carries the data and the routing, not the deductible split.
    /// </summary>
    public sealed class GiftBenefit
    {
        /// <summary>Creates a benefit.</summary>
        /// <param name="description">What the donor received.</param>
        /// <param name="fairMarketValueMinor">Fair market value in minor units, when it is known.</param>
        /// <param name="isInsubstantial">True when the benefit is insubstantial, so no disclosure is needed.</param>
        /// <param name="isIntangibleReligious">
        /// True when the benefit is an intangible religious benefit, such as a religious ceremony. Only a religious
        /// organization may treat it as one.
        /// </param>
        public GiftBenefit(string description, long? fairMarketValueMinor, bool isInsubstantial, bool isIntangibleReligious)
        {
            Description = description;
            FairMarketValueMinor = fairMarketValueMinor;
            IsInsubstantial = isInsubstantial;
            IsIntangibleReligious = isIntangibleReligious;
        }

        /// <summary>What the donor received.</summary>
        public string Description { get; }

        /// <summary>Fair market value in minor units, when it is known.</summary>
        public long? FairMarketValueMinor { get; }

        /// <summary>True when the benefit is insubstantial, so no disclosure is needed.</summary>
        public bool IsInsubstantial { get; }

        /// <summary>
        /// True when the benefit is an intangible religious benefit, such as a religious ceremony. It removes the
        /// benefit from the goods-or-services statement only at a religious organization.
        /// </summary>
        public bool IsIntangibleReligious { get; }
    }
}
