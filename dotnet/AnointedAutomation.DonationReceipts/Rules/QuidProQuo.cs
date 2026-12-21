// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.DonationReceipts.Formatting;

namespace AnointedAutomation.DonationReceipts.Rules
{
    /// <summary>
    /// The quid pro quo rule: a payment that is partly a gift and partly for goods or services is disclosed in writing
    /// when it is over 75.00, and the deductible part is the payment less the good-faith value of what the donor
    /// received. IRS Publication 1771, "Quid pro quo contributions". The rule uses integer minor units only.
    /// </summary>
    public static class QuidProQuo
    {
        /// <summary>
        /// Computes the disclosure and the deductible split for one gift.
        /// </summary>
        /// <param name="gift">The cash-type gift to judge. Not null.</param>
        /// <param name="texts">The statement table that holds the disclosure sentence. Not null.</param>
        /// <param name="organizationIsReligious">
        /// True when the charity is a religious organization, so an intangible religious benefit is not goods or
        /// services.
        /// </param>
        /// <returns>The disclosure decision, the deductible split and the findings.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">
        /// The gift is not cash-type, or a benefit that needs a value has none.
        /// </exception>
        public static QuidProQuoResult Evaluate(Gift gift, StatementTexts texts, bool organizationIsReligious)
        {
            if (gift == null)
            {
                throw new ArgumentNullException(nameof(gift));
            }
            if (texts == null)
            {
                throw new ArgumentNullException(nameof(texts));
            }

            long? payment = gift.AmountMinor;
            if (gift.Kind == GiftKind.NonCash || !payment.HasValue)
            {
                throw new ArgumentException("Gift " + gift.Id + " quid pro quo needs a cash-type gift with amountMinor.");
            }

            long paymentMinor = payment.Value;
            (long benefitValueMinor, bool hasSubstantialBenefit) = SumBenefits(gift, organizationIsReligious);

            // IRS Publication 1771, "Quid pro quo contributions": the test uses the full payment and a payment of
            // exactly 75.00 is not over the threshold, so only a larger payment needs the disclosure.
            bool disclosureRequired = hasSubstantialBenefit && paymentMinor > IrsRules.QuidProQuoThresholdMinor;
            long deductibleMinor = Deductible(paymentMinor, benefitValueMinor);
            List<ReceiptFinding> findings = BuildFindings(gift, paymentMinor, benefitValueMinor);
            string? statement = disclosureRequired ? Disclosure(texts, paymentMinor, benefitValueMinor) : null;

            return new QuidProQuoResult(disclosureRequired, paymentMinor, benefitValueMinor, deductibleMinor, statement, findings);
        }

        /// <summary>Warns when the benefit is worth more than the payment and the deduction is zero.</summary>
        private static List<ReceiptFinding> BuildFindings(Gift gift, long paymentMinor, long benefitValueMinor)
        {
            List<ReceiptFinding> findings = new List<ReceiptFinding>();
            if (benefitValueMinor > paymentMinor)
            {
                findings.Add(new ReceiptFinding(
                    "qpq.benefit-exceeds-payment",
                    ReceiptSeverity.Warning,
                    "Gift " + gift.Id + " benefit value " + MoneyFormat.Usd(benefitValueMinor) + " exceeds the payment " + MoneyFormat.Usd(paymentMinor) + ", so the deductible amount is zero.",
                    gift.Id));
            }

            return findings;
        }

        /// <summary>The donor's deduction, never negative when the benefit is worth more than the payment.</summary>
        private static long Deductible(long paymentMinor, long benefitValueMinor)
        {
            // IRS Publication 526, "Charitable Contributions": the donor subtracts the value of what they received, and
            // the deduction never falls below zero when the benefit is worth more than the payment.
            long deductibleMinor = paymentMinor - benefitValueMinor;
            if (deductibleMinor < 0L)
            {
                return 0L;
            }

            return deductibleMinor;
        }

        /// <summary>Fills the Publication 1771 disclosure sentence with the payment and the benefit value.</summary>
        private static string Disclosure(StatementTexts texts, long paymentMinor, long benefitValueMinor)
        {
            // IRS Publication 1771, "Quid pro quo contributions": the disclosure states the payment, the value of
            // what was received and that the deduction is limited to the excess.
            return texts.QuidProQuo
                .Replace("{payment}", MoneyFormat.Usd(paymentMinor))
                .Replace("{value}", MoneyFormat.Usd(benefitValueMinor));
        }

        /// <summary>Sums the benefits that count as goods or services and reports whether any was substantial.</summary>
        private static (long BenefitValueMinor, bool HasSubstantialBenefit) SumBenefits(Gift gift, bool organizationIsReligious)
        {
            long benefitValueMinor = 0L;
            bool hasSubstantialBenefit = false;
            for (int i = 0; i < gift.Benefits.Count; i++)
            {
                GiftBenefit benefit = gift.Benefits[i];
                if (benefit.IsInsubstantial)
                {
                    // IRS Publication 1771, "Quid pro quo contributions": a benefit of insubstantial value does not
                    // make the payment a quid pro quo contribution, so it never reaches the disclosure or the split.
                    continue;
                }
                if (organizationIsReligious && benefit.IsIntangibleReligious)
                {
                    // IRS Publication 1771, "Written acknowledgment": at a religious organization an intangible
                    // religious benefit is not goods or services, so it is neither disclosed nor subtracted.
                    continue;
                }

                long? fairMarketValueMinor = benefit.FairMarketValueMinor;
                if (!fairMarketValueMinor.HasValue)
                {
                    throw new ArgumentException("Gift " + gift.Id + " benefit '" + benefit.Description + "' needs fairMarketValueMinor.");
                }

                benefitValueMinor += fairMarketValueMinor.Value;
                hasSubstantialBenefit = true;
            }

            return (benefitValueMinor, hasSubstantialBenefit);
        }
    }
}
