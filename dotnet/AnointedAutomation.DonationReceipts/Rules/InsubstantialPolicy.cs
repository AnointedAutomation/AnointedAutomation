// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DonationReceipts.Rules
{
    /// <summary>
    /// The caller's test for a benefit of insubstantial value. The IRS adjusts those limits every year, so the library
    /// ships no dollar amounts and never guesses: the caller passes the three values of the year it is filing in.
    /// IRS Publication 1771, "Quid pro quo contributions".
    /// </summary>
    public sealed class InsubstantialPolicy
    {
        private const int FullPercentBasisPoints = 10000;

        /// <summary>Creates the policy from the limits of one tax year.</summary>
        /// <param name="lowCostArticleMaxMinor">
        /// The highest value, in integer minor units, at which a benefit is a low-cost article whatever the payment is.
        /// </param>
        /// <param name="maxBenefitMinor">
        /// The highest value, in integer minor units, that the percent test may treat as insubstantial.
        /// </param>
        /// <param name="maxPercentOfPaymentBasisPoints">
        /// The largest share of the payment that counts, in basis points (2000 is 20 percent, 10000 is 100 percent).
        /// </param>
        /// <exception cref="ArgumentOutOfRangeException">A limit is negative or the basis points are outside 0 to 10000.</exception>
        public InsubstantialPolicy(long lowCostArticleMaxMinor, long maxBenefitMinor, int maxPercentOfPaymentBasisPoints)
        {
            if (lowCostArticleMaxMinor < 0L)
            {
                throw new ArgumentOutOfRangeException(nameof(lowCostArticleMaxMinor), "The low-cost article limit cannot be negative.");
            }
            if (maxBenefitMinor < 0L)
            {
                throw new ArgumentOutOfRangeException(nameof(maxBenefitMinor), "The benefit cap cannot be negative.");
            }
            if (maxPercentOfPaymentBasisPoints < 0 || maxPercentOfPaymentBasisPoints > FullPercentBasisPoints)
            {
                throw new ArgumentOutOfRangeException(nameof(maxPercentOfPaymentBasisPoints), "The share of the payment is expressed in basis points from 0 to 10000.");
            }

            LowCostArticleMaxMinor = lowCostArticleMaxMinor;
            MaxBenefitMinor = maxBenefitMinor;
            MaxPercentOfPaymentBasisPoints = maxPercentOfPaymentBasisPoints;
        }

        /// <summary>The highest value at which a benefit is a low-cost article, in integer minor units.</summary>
        public long LowCostArticleMaxMinor { get; }

        /// <summary>The highest value the percent test treats as insubstantial, in integer minor units.</summary>
        public long MaxBenefitMinor { get; }

        /// <summary>The largest share of the payment that counts, in basis points.</summary>
        public int MaxPercentOfPaymentBasisPoints { get; }

        /// <summary>
        /// Returns true when the benefit is insubstantial: at most the low-cost article limit, or at most both the
        /// benefit cap and the allowed share of the payment. The share is integer arithmetic, so no rounding creeps in.
        /// </summary>
        /// <param name="paymentMinor">The whole payment in integer minor units.</param>
        /// <param name="benefitValueMinor">The good-faith value of the benefit in integer minor units.</param>
        /// <returns>True when the benefit is insubstantial, so no disclosure is needed for it.</returns>
        /// <exception cref="ArgumentOutOfRangeException">A value is negative.</exception>
        public bool IsInsubstantial(long paymentMinor, long benefitValueMinor)
        {
            if (paymentMinor < 0L)
            {
                throw new ArgumentOutOfRangeException(nameof(paymentMinor), "A payment cannot be negative.");
            }
            if (benefitValueMinor < 0L)
            {
                throw new ArgumentOutOfRangeException(nameof(benefitValueMinor), "A benefit value cannot be negative.");
            }

            // IRS Publication 1771, "Quid pro quo contributions": a low-cost article is insubstantial whatever the
            // payment is.
            if (benefitValueMinor <= LowCostArticleMaxMinor)
            {
                return true;
            }

            // The share is computed without multiplying the payment, so a large amount cannot overflow.
            long shareMinor = (paymentMinor / FullPercentBasisPoints) * MaxPercentOfPaymentBasisPoints
                + (paymentMinor % FullPercentBasisPoints) * MaxPercentOfPaymentBasisPoints / FullPercentBasisPoints;

            return benefitValueMinor <= MaxBenefitMinor && benefitValueMinor <= shareMinor;
        }
    }
}
