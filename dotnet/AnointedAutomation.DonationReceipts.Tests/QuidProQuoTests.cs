// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.DonationReceipts.Rules;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// Covers #828: the quid pro quo disclosure over 75.00 and the deductible split, in integer minor units, with the
    /// boundary at exactly 75.00 and the one warning the rule can raise.
    /// </summary>
    public class QuidProQuoTests
    {
        private static Gift CashGift(long amountMinor, IReadOnlyList<GiftBenefit> benefits)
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
                benefits);
        }

        private static List<GiftBenefit> Ticket(long valueMinor)
        {
            return new List<GiftBenefit> { new GiftBenefit("A concert ticket", valueMinor, false, false) };
        }

        /// <summary>
        /// Proves the Publication 1771 example holds: a 100.00 payment with a 40.00 ticket is disclosed, 60.00 is
        /// deductible, and the disclosure names both amounts.
        /// </summary>
        [Fact]
        public void Evaluate_100With40Ticket_DisclosesAnd60Deductible()
        {
            QuidProQuoResult result = QuidProQuo.Evaluate(CashGift(10000L, Ticket(4000L)), StatementTexts.Pub1771, false);

            Assert.True(result.DisclosureRequired);
            Assert.Equal(10000L, result.PaymentMinor);
            Assert.Equal(4000L, result.BenefitValueMinor);
            Assert.Equal(6000L, result.DeductibleMinor);
            Assert.NotNull(result.Statement);
            Assert.Contains("$100.00", result.Statement, StringComparison.Ordinal);
            Assert.Contains("$40.00", result.Statement, StringComparison.Ordinal);
            Assert.Empty(result.Findings);
        }

        /// <summary>Proves a payment of exactly 75.00 is not over the threshold, so no disclosure is required.</summary>
        [Fact]
        public void Evaluate_7500_NotRequired()
        {
            QuidProQuoResult result = QuidProQuo.Evaluate(CashGift(7500L, Ticket(4000L)), StatementTexts.Pub1771, false);

            Assert.False(result.DisclosureRequired);
            Assert.Null(result.Statement);
            Assert.Equal(3500L, result.DeductibleMinor);
        }

        /// <summary>Proves one cent over the threshold needs the disclosure, so the boundary is not an off-by-one.</summary>
        [Fact]
        public void Evaluate_7501_Required()
        {
            QuidProQuoResult result = QuidProQuo.Evaluate(CashGift(7501L, Ticket(4000L)), StatementTexts.Pub1771, false);

            Assert.True(result.DisclosureRequired);
            Assert.NotNull(result.Statement);
        }

        /// <summary>
        /// Proves a benefit worth more than the payment keeps the deduction at zero and raises one Warning named
        /// <c>qpq.benefit-exceeds-payment</c> for the gift.
        /// </summary>
        [Fact]
        public void Evaluate_BenefitExceedsPayment_DeductibleZeroAndWarning()
        {
            QuidProQuoResult result = QuidProQuo.Evaluate(CashGift(5000L, Ticket(9000L)), StatementTexts.Pub1771, false);

            Assert.Equal(0L, result.DeductibleMinor);
            ReceiptFinding finding = Assert.Single(result.Findings);
            Assert.Equal("qpq.benefit-exceeds-payment", finding.Code);
            Assert.Equal(ReceiptSeverity.Warning, finding.Severity);
            Assert.Equal("gift-1", finding.SubjectId);
        }

        /// <summary>
        /// Proves an insubstantial benefit is not disclosed and not subtracted: the whole payment stays deductible and
        /// the benefit value counts as zero.
        /// </summary>
        [Fact]
        public void Evaluate_OnlyInsubstantial_NoDisclosureFullDeduction()
        {
            List<GiftBenefit> benefits = new List<GiftBenefit> { new GiftBenefit("A bookmark", 5000L, true, false) };

            QuidProQuoResult result = QuidProQuo.Evaluate(CashGift(10000L, benefits), StatementTexts.Pub1771, false);

            Assert.False(result.DisclosureRequired);
            Assert.Null(result.Statement);
            Assert.Equal(10000L, result.DeductibleMinor);
            Assert.Equal(0L, result.BenefitValueMinor);
        }

        /// <summary>Proves a substantial benefit without a value fails fast and names the gift.</summary>
        [Fact]
        public void Evaluate_MissingValue_ThrowsNamingGift()
        {
            List<GiftBenefit> benefits = new List<GiftBenefit> { new GiftBenefit("A concert ticket", null, false, false) };

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => QuidProQuo.Evaluate(CashGift(10000L, benefits), StatementTexts.Pub1771, false));

            Assert.Equal("Gift gift-1 benefit 'A concert ticket' needs fairMarketValueMinor.", error.Message);
            Assert.Contains("gift-1", error.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves a payment under the threshold still has its deduction reduced by the benefit, because Publication 526
        /// applies to every payment even when no disclosure is due.
        /// </summary>
        [Fact]
        public void Evaluate_BelowThresholdWithBenefit_ReducesDeductibleWithoutDisclosure()
        {
            QuidProQuoResult result = QuidProQuo.Evaluate(CashGift(5000L, Ticket(1000L)), StatementTexts.Pub1771, false);

            Assert.False(result.DisclosureRequired);
            Assert.Equal(4000L, result.DeductibleMinor);
        }

        /// <summary>
        /// Proves an intangible religious benefit is not goods or services at a religious organization: no disclosure
        /// and no subtraction.
        /// </summary>
        [Fact]
        public void Evaluate_ReligiousIntangibleAtReligiousOrg_NotDisclosed()
        {
            List<GiftBenefit> benefits = new List<GiftBenefit> { new GiftBenefit("A religious ceremony", 4000L, false, true) };

            QuidProQuoResult result = QuidProQuo.Evaluate(CashGift(10000L, benefits), StatementTexts.Pub1771, true);

            Assert.False(result.DisclosureRequired);
            Assert.Equal(0L, result.BenefitValueMinor);
            Assert.Equal(10000L, result.DeductibleMinor);
        }

        /// <summary>
        /// Proves the same benefit is ordinary goods or services at a non-religious organization, so the disclosure is
        /// required and the value is subtracted.
        /// </summary>
        [Fact]
        public void Evaluate_ReligiousIntangibleAtNonReligiousOrg_Disclosed()
        {
            List<GiftBenefit> benefits = new List<GiftBenefit> { new GiftBenefit("A religious ceremony", 4000L, false, true) };

            QuidProQuoResult result = QuidProQuo.Evaluate(CashGift(10000L, benefits), StatementTexts.Pub1771, false);

            Assert.True(result.DisclosureRequired);
            Assert.Equal(4000L, result.BenefitValueMinor);
            Assert.Equal(6000L, result.DeductibleMinor);
        }

        /// <summary>Proves a non-cash gift is rejected with the exact message, because only a cash payment is bordered by a value.</summary>
        [Fact]
        public void Evaluate_NonCashGift_Throws()
        {
            Gift gift = new Gift(
                "gift-1",
                "donor-1",
                new DateOnly(2026, 12, 1),
                GiftKind.NonCash,
                null,
                "USD",
                "A used piano",
                NonCashCategory.Property,
                null,
                new List<GiftBenefit>());

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => QuidProQuo.Evaluate(gift, StatementTexts.Pub1771, false));

            Assert.Equal("Gift gift-1 quid pro quo needs a cash-type gift with amountMinor.", error.Message);
        }

        /// <summary>Proves both required arguments are checked, so no result is built from a null.</summary>
        [Fact]
        public void Evaluate_NullArguments_Throw()
        {
            Gift gift = CashGift(10000L, Ticket(4000L));

            Assert.Throws<ArgumentNullException>(() => QuidProQuo.Evaluate(null!, StatementTexts.Pub1771, false));
            Assert.Throws<ArgumentNullException>(() => QuidProQuo.Evaluate(gift, null!, false));
        }
    }
}
