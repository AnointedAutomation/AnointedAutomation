// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.DonationReceipts;
using AnointedAutomation.DonationReceipts.Abstractions;
using AnointedAutomation.DonationReceipts.Receipts;
using AnointedAutomation.DonationReceipts.Rules;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>Covers #829: a non-cash acknowledgment describes the property and never values it.</summary>
    public class NonCashReceiptTests
    {

        /// <summary>
        /// Proves a cash-type receipt still carries its amount and prints no non-cash description, so the non-cash path
        /// does not leak into the ordinary one.
        /// </summary>
        [Fact]
        public void Build_Cash_GetsAmountAndNoNonCashDescription()
        {
            Gift gift = Gift(GiftKind.Cash, 12500L, null, NonCashCategory.None);

            Receipt receipt = ReceiptBuilder.Build(Organization(), Donor(), gift, Options());

            Assert.Equal(12500L, receipt.AmountMinor);
            Assert.Null(receipt.NonCashDescription);
        }

        /// <summary>
        /// Proves a gift acknowledged to a different donor is an argument error instead of a receipt that credits the
        /// wrong person.
        /// </summary>
        [Fact]
        public void Build_GiftOfAnotherDonor_Throws()
        {
            Gift gift = Gift(GiftKind.Cash, 12500L, null, NonCashCategory.None);
            Donor other = new Donor("donor-2", "Other Donor", "Donor", Address(), new List<string>(), null);

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => ReceiptBuilder.Build(Organization(), other, gift, Options()));

            Assert.Equal("Gift gift-1 belongs to donor donor-1, not donor-2.", error.Message);
        }

        /// <summary>
        /// Proves the description names the category and the free text, so the printed line says what kind of property
        /// was given, and the receipt keeps the gift identity without a value.
        /// </summary>
        [Fact]
        public void Build_NonCash_DescriptionNamesCategoryAndText()
        {
            Gift gift = Gift(GiftKind.NonCash, null, "100 shares of an index fund", NonCashCategory.Securities);

            Receipt receipt = ReceiptBuilder.Build(Organization(), Donor(), gift, Options());

            Assert.Equal("Securities: 100 shares of an index fund", receipt.NonCashDescription);
            Assert.Equal(gift.Id, receipt.GiftId);
            Assert.Equal(gift.DonorId, receipt.DonorId);
            Assert.Null(receipt.AmountMinor);
            Assert.Equal(StatementTexts.Pub1771.NoGoodsOrServices, receipt.Statement);
            Assert.DoesNotContain("$", receipt.ToJson(), StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves a non-cash receipt carries "Vehicle: 2012 sedan", no amount and no dollar sign anywhere in its JSON,
        /// so the acknowledgment describes the property without valuing it (IRS Publication 526).
        /// </summary>
        [Fact]
        public void Build_NonCash_HasDescriptionNoDollar()
        {
            Gift gift = Gift(GiftKind.NonCash, null, "2012 sedan", NonCashCategory.Vehicle);

            Receipt receipt = ReceiptBuilder.Build(Organization(), Donor(), gift, Options());

            Assert.Equal("Vehicle: 2012 sedan", receipt.NonCashDescription);
            Assert.Null(receipt.AmountMinor);
            string json = receipt.ToJson();
            Assert.Contains("Vehicle: 2012 sedan", json, StringComparison.Ordinal);
            Assert.DoesNotContain("$", json, StringComparison.Ordinal);
        }
        /// <summary>Builds a test address.</summary>
        /// <returns>The address.</returns>
        private static PostalAddress Address()
        {
            return new PostalAddress("1 Example Way", null, "Exampleville", "EX", "00000", "US");
        }

        /// <summary>Builds a test donor.</summary>
        /// <returns>The donor.</returns>
        private static Donor Donor()
        {
            return new Donor("donor-1", "Example Donor", "Donor", Address(), new List<string>(), null);
        }

        /// <summary>Builds a test gift.</summary>
        /// <param name="kind">The gift kind.</param>
        /// <param name="amountMinor">The amount in minor units, or null.</param>
        /// <param name="description">The non-cash description, or null.</param>
        /// <param name="nonCashCategory">The non-cash category.</param>
        /// <returns>The gift.</returns>
        private static Gift Gift(GiftKind kind, long? amountMinor, string? description, NonCashCategory nonCashCategory)
        {
            return new Gift(
                "gift-1",
                "donor-1",
                new DateOnly(2026, 12, 1),
                (kind, amountMinor, "USD"),
                (description, nonCashCategory),
                null,
                new List<GiftBenefit>());
        }

        /// <summary>Builds the receipt options used by these tests.</summary>
        /// <returns>The options.</returns>
        private static ReceiptOptions Options()
        {
            return new ReceiptOptions(
                StatementTexts.Pub1771,
                new FixedClock(new DateOnly(2027, 1, 15)),
                new InMemoryReceiptNumbering("R-", 1L),
                null);
        }

        /// <summary>Builds a test organization.</summary>
        /// <returns>The organization.</returns>
        private static Organization Organization()
        {
            return new Organization("Example Charity", "12-3456789", Address(), false, null, null);
        }
    }
}
