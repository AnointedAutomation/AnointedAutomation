// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.DonationReceipts.Formatting;

namespace AnointedAutomation.DonationReceipts.Rules
{
    /// <summary>
    /// Decides whether a gift needs the quid pro quo disclosure and, when it does, splits the payment into the
    /// deductible part and the value of what the donor received. IRS Publication 1771, "Quid pro quo contributions".
    /// The rule is per gift; it never combines gifts.
    /// </summary>
    public static class QuidProQuoRules
    {
        /// <summary>
        /// Evaluates the disclosure for one cash-type gift.
        /// </summary>
        /// <param name="gift">The gift to judge. Not null.</param>
        /// <param name="reportableBenefits">
        /// The goods or services the receipt already counts: substantial, and at a religious organization not an
        /// intangible religious benefit. Not null.
        /// </param>
        /// <param name="texts">The statement texts, for the disclosure wording. Not null.</param>
        /// <returns>
        /// The disclosure and the deductible split, or null when no disclosure is required: a payment of 75.00 or less,
        /// a non-cash gift (there is no payment), or no reportable goods or services.
        /// </returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">
        /// A cash-type gift has no amount, or a benefit that counts has no good-faith value.
        /// </exception>
        public static QuidProQuoResult? Evaluate(Gift gift, IReadOnlyList<GiftBenefit> reportableBenefits, StatementTexts texts)
        {
            if (gift == null)
            {
                throw new ArgumentNullException(nameof(gift));
            }
            if (reportableBenefits == null)
            {
                throw new ArgumentNullException(nameof(reportableBenefits));
            }
            if (texts == null)
            {
                throw new ArgumentNullException(nameof(texts));
            }

            // IRS Publication 1771, "Quid pro quo contributions": a gift of property has no payment to split, and a
            // gift that came with nothing in return has nothing to disclose.
            if (gift.Kind == GiftKind.NonCash || reportableBenefits.Count == 0)
            {
                return null;
            }

            long? amountMinor = gift.AmountMinor;
            if (!amountMinor.HasValue)
            {
                throw new ArgumentException("Gift " + gift.Id + " has no amount, so its quid pro quo disclosure cannot be judged.");
            }

            // The 75.00 test uses the full payment, not the deductible part, and the disclosure is required for a
            // payment of more than 75.00, so exactly 75.00 does not need one.
            if (amountMinor.Value <= IrsRules.QuidProQuoThresholdMinor)
            {
                return null;
            }

            long benefitValueMinor = 0L;
            for (int i = 0; i < reportableBenefits.Count; i++)
            {
                GiftBenefit benefit = reportableBenefits[i];
                long? fairMarketValueMinor = benefit.FairMarketValueMinor;
                if (!fairMarketValueMinor.HasValue)
                {
                    throw new ArgumentException("Gift " + gift.Id + " benefit '" + benefit.Description + "' needs fairMarketValueMinor.");
                }

                benefitValueMinor += fairMarketValueMinor.Value;
            }

            string disclosure = texts.QuidProQuo
                .Replace("{payment}", MoneyFormat.Usd(amountMinor.Value))
                .Replace("{value}", MoneyFormat.Usd(benefitValueMinor));
            return new QuidProQuoResult(amountMinor.Value, benefitValueMinor, disclosure);
        }
    }
}
