// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.DonationReceipts.Formatting;

namespace AnointedAutomation.DonationReceipts.Rules
{
    /// <summary>
    /// The quid pro quo disclosure of one payment: what the donor paid, the good-faith value of the goods or services
    /// the donor received, the part of the payment the donor may deduct and the exact disclosure text. IRS Publication
    /// 1771, "Quid pro quo contributions": the disclosure is required for a payment of more than 75.00 made partly as a
    /// gift and partly for goods or services, and the 75.00 test uses the full payment, not the deductible part.
    /// </summary>
    public sealed class QuidProQuoResult
    {
        /// <summary>Creates a quid pro quo result.</summary>
        /// <param name="paymentMinor">The full payment in integer minor units. Never negative.</param>
        /// <param name="benefitValueMinor">
        /// The summed good-faith value of the goods or services provided, in integer minor units. Never negative.
        /// </param>
        /// <param name="disclosure">The disclosure text, with the amounts already filled in. Not null or empty.</param>
        /// <exception cref="ArgumentOutOfRangeException">A payment or value is negative.</exception>
        /// <exception cref="ArgumentException"><paramref name="disclosure"/> is null or empty.</exception>
        public QuidProQuoResult(long paymentMinor, long benefitValueMinor, string disclosure)
        {
            if (paymentMinor < 0L)
            {
                throw new ArgumentOutOfRangeException(nameof(paymentMinor), "A payment must not be negative.");
            }
            if (benefitValueMinor < 0L)
            {
                throw new ArgumentOutOfRangeException(nameof(benefitValueMinor), "A benefit value must not be negative.");
            }
            if (string.IsNullOrWhiteSpace(disclosure))
            {
                throw new ArgumentException("A quid pro quo result needs a disclosure text.", nameof(disclosure));
            }

            PaymentMinor = paymentMinor;
            BenefitValueMinor = benefitValueMinor;
            // IRS Publication 1771, "Quid pro quo contributions": the deductible amount is the payment minus the
            // good-faith value of the goods or services. A benefit worth more than the payment leaves nothing
            // deductible, and a negative deduction would be a wrong claim, so the result never goes below zero.
            DeductibleMinor = paymentMinor > benefitValueMinor ? paymentMinor - benefitValueMinor : 0L;
            Disclosure = disclosure;
        }

        /// <summary>The full payment in integer minor units.</summary>
        public long PaymentMinor { get; }

        /// <summary>The summed good-faith value of the goods or services provided.</summary>
        public long BenefitValueMinor { get; }

        /// <summary>The part of the payment the donor may deduct: the payment minus the benefit value, never below zero.</summary>
        public long DeductibleMinor { get; }

        /// <summary>The disclosure text with the amounts filled in.</summary>
        public string Disclosure { get; }

        /// <summary>Formats the deductible part as US dollars, for a template.</summary>
        /// <returns>The deductible amount as <c>$60.00</c>.</returns>
        public string DeductibleText()
        {
            return MoneyFormat.Usd(DeductibleMinor);
        }
    }
}
