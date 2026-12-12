// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.DonationReceipts;
using AnointedAutomation.DonationReceipts.Rules;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// Covers #828: the quid pro quo disclosure over 75.00, the deductible split and the amount subtraction.
    /// </summary>
    public class QuidProQuoTests
    {
        private static Gift CashGift(long amountMinor)
        {
            return new Gift(
                "gift-1",
                "donor-1",
                new DateOnly(2026, 12, 1),
                GiftKind.Cash,
                amountMinor,
                "USD",
                null,
                NonCashCategory.None,
                null,
                new List<GiftBenefit>());
        }

        private static List<GiftBenefit> Ticket()
        {
            return new List<GiftBenefit> { new GiftBenefit("A concert ticket", 4000L, false, false) };
        }

        /// <summary>Proves a 100.00 payment with a 40.00 benefit splits into a 60.00 deduction and the disclosure.</summary>
        [Fact]
        public void Evaluate_Over75WithBenefit_ReturnsTheSplit()
        {
            QuidProQuoResult? result = QuidProQuoRules.Evaluate(CashGift(10000L), Ticket(), StatementTexts.Pub1771);

            QuidProQuoResult value = Assert.IsType<QuidProQuoResult>(result);
            Assert.Equal(10000L, value.PaymentMinor);
            Assert.Equal(4000L, value.BenefitValueMinor);
            Assert.Equal(6000L, value.DeductibleMinor);
            Assert.Equal("$60.00", value.DeductibleText());
            Assert.Equal(
                "The amount of the contribution deductible for federal income tax purposes is limited to the excess of $100.00 over the value of goods or services provided, $40.00.",
                value.Disclosure);
        }

        /// <summary>Proves exactly 75.00 needs no disclosure, because the rule applies to a payment of more than 75.00.</summary>
        [Fact]
        public void Evaluate_Exactly75_ReturnsNull()
        {
            Assert.Null(QuidProQuoRules.Evaluate(CashGift(7500L), Ticket(), StatementTexts.Pub1771));
        }

        /// <summary>Proves 75.01 needs the disclosure, so the boundary is not an off-by-one in the other direction.</summary>
        [Fact]
        public void Evaluate_OneAbove75_ReturnsTheSplit()
        {
            QuidProQuoResult value = Assert.IsType<QuidProQuoResult>(
                QuidProQuoRules.Evaluate(CashGift(7501L), Ticket(), StatementTexts.Pub1771));

            Assert.Equal(7501L, value.PaymentMinor);
            Assert.Equal(3501L, value.DeductibleMinor);
        }

        /// <summary>Proves a benefit worth more than the payment leaves nothing deductible, never a negative amount.</summary>
        [Fact]
        public void Evaluate_BenefitAbovePayment_DeductibleIsZero()
        {
            List<GiftBenefit> benefits = new List<GiftBenefit> { new GiftBenefit("A banquet", 15000L, false, false) };

            QuidProQuoResult value = Assert.IsType<QuidProQuoResult>(
                QuidProQuoRules.Evaluate(CashGift(10000L), benefits, StatementTexts.Pub1771));

            Assert.Equal(0L, value.DeductibleMinor);
            Assert.Equal("$0.00", value.DeductibleText());
        }

        /// <summary>Proves a gift with no reportable goods or services has nothing to disclose.</summary>
        [Fact]
        public void Evaluate_NoBenefits_ReturnsNull()
        {
            Assert.Null(QuidProQuoRules.Evaluate(CashGift(50000L), new List<GiftBenefit>(), StatementTexts.Pub1771));
        }

        /// <summary>Proves a non-cash gift has no payment to split, so it never carries a quid pro quo disclosure.</summary>
        [Fact]
        public void Evaluate_NonCashGift_ReturnsNull()
        {
            Gift piano = new Gift(
                "gift-1",
                "donor-1",
                new DateOnly(2026, 12, 1),
                GiftKind.NonCash,
                null,
                "USD",
                "A used piano",
                NonCashCategory.Property,
                null,
                Ticket());

            Assert.Null(QuidProQuoRules.Evaluate(piano, Ticket(), StatementTexts.Pub1771));
        }

        /// <summary>Proves a benefit that counts and has no value fails fast instead of inventing a price.</summary>
        [Fact]
        public void Evaluate_BenefitWithoutValue_Throws()
        {
            List<GiftBenefit> benefits = new List<GiftBenefit> { new GiftBenefit("A concert ticket", null, false, false) };

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => QuidProQuoRules.Evaluate(CashGift(10000L), benefits, StatementTexts.Pub1771));

            Assert.Equal("Gift gift-1 benefit 'A concert ticket' needs fairMarketValueMinor.", error.Message);
        }

        /// <summary>Proves a result below zero benefit value or with no disclosure text cannot be built.</summary>
        [Fact]
        public void Construct_NegativeOrEmpty_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new QuidProQuoResult(-1L, 0L, "Text."));
            Assert.Throws<ArgumentOutOfRangeException>(() => new QuidProQuoResult(1L, -1L, "Text."));
            Assert.Throws<ArgumentException>(() => new QuidProQuoResult(1L, 0L, " "));
        }

        /// <summary>Proves every argument of the rule is checked, so no disclosure is computed from a null.</summary>
        [Fact]
        public void Evaluate_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => QuidProQuoRules.Evaluate(null!, Ticket(), StatementTexts.Pub1771));
            Assert.Throws<ArgumentNullException>(() => QuidProQuoRules.Evaluate(CashGift(10000L), null!, StatementTexts.Pub1771));
            Assert.Throws<ArgumentNullException>(() => QuidProQuoRules.Evaluate(CashGift(10000L), Ticket(), null!));
        }
    }
}
