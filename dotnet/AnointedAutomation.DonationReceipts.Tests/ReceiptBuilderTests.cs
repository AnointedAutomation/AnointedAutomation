// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.DonationReceipts.Abstractions;
using AnointedAutomation.DonationReceipts.Receipts;
using AnointedAutomation.DonationReceipts.Rules;
using Xunit;

using static AnointedAutomation.DonationReceipts.Tests.GiftFixtures;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// Covers #827: one gift becomes one receipt with the acknowledgment level, the exact goods-or-services
    /// statement, the rule path and the typed findings, deterministically.
    /// </summary>
    public class ReceiptBuilderTests
    {

        /// <summary>Proves a 249.99 gift is Recommended and still carries the exact no goods or services statement.</summary>
        [Fact]
        public void Build_24999_IsRecommended()
        {
            Receipt receipt = ReceiptBuilder.Build(
                Organization(false),
                Donor(),
                CashGift(24999L, new List<GiftBenefit>()),
                Options(new DateOnly(2027, 1, 15), null));

            Assert.Equal(AcknowledgmentLevel.Recommended, receipt.Acknowledgment);
            Assert.Equal("No goods or services were provided in exchange for this contribution.", receipt.Statement);
            Assert.Equal(StatementTexts.Pub1771.NoGoodsOrServices, receipt.Statement);
            Assert.Equal(ReceiptPath.Standard, receipt.Path);
        }

        /// <summary>Proves a gift of exactly 250.00 is Required, because the IRS threshold is "250 or more".</summary>
        [Fact]
        public void Build_25000_IsRequired()
        {
            Receipt receipt = ReceiptBuilder.Build(
                Organization(false),
                Donor(),
                CashGift(25000L, new List<GiftBenefit>()),
                Options(new DateOnly(2027, 1, 15), null));

            Assert.Equal(AcknowledgmentLevel.Required, receipt.Acknowledgment);
            Assert.Equal(StatementTexts.Pub1771.NoGoodsOrServices, receipt.Statement);
        }

        /// <summary>Proves anything above 250.00 is Required too, so the boundary is not an off-by-one.</summary>
        [Fact]
        public void Build_25001_IsRequired()
        {
            Receipt receipt = ReceiptBuilder.Build(
                Organization(false),
                Donor(),
                CashGift(25001L, new List<GiftBenefit>()),
                Options(new DateOnly(2027, 1, 15), null));

            Assert.Equal(AcknowledgmentLevel.Required, receipt.Acknowledgment);
        }

        /// <summary>Proves an issue date after the donor's filing deadline adds one timing warning.</summary>
        [Fact]
        public void Build_AfterFilingDeadline_AddsTimingWarning()
        {
            Receipt receipt = ReceiptBuilder.Build(
                Organization(false),
                Donor(),
                CashGift(30000L, new List<GiftBenefit>()),
                Options(new DateOnly(2027, 5, 1), new DateOnly(2027, 4, 15)));

            ReceiptFinding finding = Assert.Single(receipt.Findings);
            Assert.Equal("receipt.timing", finding.Code);
            Assert.Equal(ReceiptSeverity.Warning, finding.Severity);
            Assert.Equal("gift-1", finding.SubjectId);
        }

        /// <summary>Proves an empty statement text is an error finding, sorted with the timing warning by code.</summary>
        [Fact]
        public void Build_EmptyStatement_AddsMissingStatementError()
        {
            StatementTexts texts = new StatementTexts(
                " ",
                StatementTexts.Pub1771.IntangibleReligiousBenefits,
                StatementTexts.Pub1771.GoodsOrServicesProvided,
                StatementTexts.Pub1771.QuidProQuo);
            ReceiptOptions options = new ReceiptOptions(
                texts,
                new FixedClock(new DateOnly(2027, 5, 1)),
                new InMemoryReceiptNumbering("R-", 1L),
                new DateOnly(2027, 4, 15));

            Receipt receipt = ReceiptBuilder.Build(Organization(false), Donor(), CashGift(30000L, new List<GiftBenefit>()), options);

            Assert.Equal(2, receipt.Findings.Count);
            Assert.Equal("receipt.missing-statement", receipt.Findings[0].Code);
            Assert.Equal(ReceiptSeverity.Error, receipt.Findings[0].Severity);
            Assert.Equal("receipt.timing", receipt.Findings[1].Code);
        }

        /// <summary>Proves a euro gift is rejected with the exact message, because the IRS thresholds are US dollars.</summary>
        [Fact]
        public void Build_EuroGift_Throws()
        {
            Gift gift = new Gift(
                "gift-1",
                "donor-1",
                new DateOnly(2026, 12, 1),
                (GiftKind.Cash, 10000L, "EUR"),
                (null, NonCashCategory.None),
                null,
                new List<GiftBenefit>());

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => ReceiptBuilder.Build(Organization(false), Donor(), gift, Options(new DateOnly(2027, 1, 15), null)));

            Assert.Equal("Gift gift-1 currency EUR is not USD; IRS receipt rules apply to USD only.", error.Message);
        }

        /// <summary>Proves the receipt carries the organization, donor and gift identity and the issue date.</summary>
        [Fact]
        public void Build_FillsReceiptFields()
        {
            Receipt receipt = ReceiptBuilder.Build(
                Organization(false),
                Donor(),
                CashGift(12500L, new List<GiftBenefit>()),
                Options(new DateOnly(2027, 1, 15), null));

            Assert.Equal("R-000001", receipt.ReceiptNumber);
            Assert.Equal(new DateOnly(2027, 1, 15), receipt.IssuedOn);
            Assert.Equal("Example Charity", receipt.OrganizationName);
            Assert.Equal("12-3456789", receipt.OrganizationEin);
            Assert.Equal("donor-1", receipt.DonorId);
            Assert.Equal("Example Donor", receipt.DonorName);
            Assert.Equal("gift-1", receipt.GiftId);
            Assert.Equal(new DateOnly(2026, 12, 1), receipt.GiftDate);
            Assert.Equal(12500L, receipt.AmountMinor);
            Assert.Null(receipt.NonCashDescription);
            Assert.Equal(AcknowledgmentLevel.Recommended, receipt.Acknowledgment);
            Assert.Empty(receipt.Findings);
        }

        /// <summary>Proves an insubstantial benefit does not route the gift to quid pro quo or into the statement.</summary>
        [Fact]
        public void Build_InsubstantialBenefit_StaysStandard()
        {
            List<GiftBenefit> benefits = new List<GiftBenefit> { new GiftBenefit("A bookmark", 200L, true, false) };

            Receipt receipt = ReceiptBuilder.Build(
                Organization(false),
                Donor(),
                CashGift(10000L, benefits),
                Options(new DateOnly(2027, 1, 15), null));

            Assert.Equal(ReceiptPath.Standard, receipt.Path);
            Assert.Equal(StatementTexts.Pub1771.NoGoodsOrServices, receipt.Statement);
        }

        /// <summary>Proves a benefit that needs a value but has none fails fast, naming the gift and the benefit.</summary>
        [Fact]
        public void Build_MissingBenefitValue_Throws()
        {
            List<GiftBenefit> benefits = new List<GiftBenefit> { new GiftBenefit("A concert ticket", null, false, false) };

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => ReceiptBuilder.Build(Organization(false), Donor(), CashGift(10000L, benefits), Options(new DateOnly(2027, 1, 15), null)));

            Assert.Equal("Gift gift-1 benefit 'A concert ticket' needs fairMarketValueMinor.", error.Message);
        }

        /// <summary>Proves several reportable benefits are described in order and their values are summed once.</summary>
        [Fact]
        public void Build_MultipleBenefits_JoinDescriptionsAndSumValues()
        {
            List<GiftBenefit> benefits = new List<GiftBenefit>
            {
                new GiftBenefit("A dinner", 2500L, false, false),
                new GiftBenefit("A book", 1500L, false, false)
            };

            Receipt receipt = ReceiptBuilder.Build(
                Organization(false),
                Donor(),
                CashGift(10000L, benefits),
                Options(new DateOnly(2027, 1, 15), null));

            Assert.StartsWith(
                "In exchange for this contribution, the organization provided A dinner, A book with a good-faith estimated value of $40.00.",
                receipt.Statement,
                StringComparison.Ordinal);
            Assert.NotNull(receipt.QuidProQuoResult);
            Assert.Equal(6000L, receipt.QuidProQuoResult.DeductibleMinor);
        }

        /// <summary>Proves the timing rule is off when the caller gives no filing deadline, which is the default.</summary>
        [Fact]
        public void Build_NoDeadline_NoTimingFinding()
        {
            Receipt receipt = ReceiptBuilder.Build(
                Organization(false),
                Donor(),
                CashGift(30000L, new List<GiftBenefit>()),
                Options(new DateOnly(2027, 5, 1), null));

            Assert.Empty(receipt.Findings);
        }

        /// <summary>
        /// Proves a non-cash gift that also came with a 50.00 dinner states the goods and services instead of falsely
        /// claiming none were provided.
        /// </summary>
        [Fact]
        public void Build_NonCashWithBenefit_UsesGoodsOrServicesStatement()
        {
            Gift gift = new Gift(
                "gift-1",
                "donor-1",
                new DateOnly(2026, 12, 1),
                (GiftKind.NonCash, null, "USD"),
                ("A used piano", NonCashCategory.Property),
                null,
                new List<GiftBenefit> { new GiftBenefit("A dinner", 5000L, false, false) });

            Receipt receipt = ReceiptBuilder.Build(Organization(false), Donor(), gift, Options(new DateOnly(2027, 1, 15), null));

            Assert.Equal(ReceiptPath.NonCash, receipt.Path);
            Assert.Equal("Property: A used piano", receipt.NonCashDescription);
            Assert.Equal(
                "In exchange for this contribution, the organization provided A dinner with a good-faith estimated value of $50.00.",
                receipt.Statement);
            Assert.NotEqual(StatementTexts.Pub1771.NoGoodsOrServices, receipt.Statement);
        }

        /// <summary>Proves a non-cash gift is always Required, has no amount, and carries its description not a value.</summary>
        [Fact]
        public void Build_NonCash_IsRequiredAndNoAmount()
        {
            Gift gift = new Gift(
                "gift-1",
                "donor-1",
                new DateOnly(2026, 12, 1),
                (GiftKind.NonCash, null, "USD"),
                ("A used piano", NonCashCategory.Property),
                null,
                new List<GiftBenefit>());

            Receipt receipt = ReceiptBuilder.Build(Organization(false), Donor(), gift, Options(new DateOnly(2027, 1, 15), null));

            Assert.Equal(AcknowledgmentLevel.Required, receipt.Acknowledgment);
            Assert.Null(receipt.AmountMinor);
            Assert.Equal("Property: A used piano", receipt.NonCashDescription);
            Assert.Equal(ReceiptPath.NonCash, receipt.Path);
            Assert.Equal(StatementTexts.Pub1771.NoGoodsOrServices, receipt.Statement);
        }

        /// <summary>Proves the same intangible religious benefit is ordinary goods or services at a non-religious organization.</summary>
        [Fact]
        public void Build_NonReligiousIntangible_DoesNotUseReligiousStatement()
        {
            List<GiftBenefit> benefits = new List<GiftBenefit> { new GiftBenefit("A religious ceremony", 4000L, false, true) };

            Receipt receipt = ReceiptBuilder.Build(
                Organization(false),
                Donor(),
                CashGift(30000L, benefits),
                Options(new DateOnly(2027, 1, 15), null));

            Assert.Equal(ReceiptPath.QuidProQuo, receipt.Path);
            Assert.NotEqual(StatementTexts.Pub1771.IntangibleReligiousBenefits, receipt.Statement);
            Assert.StartsWith(
                "In exchange for this contribution, the organization provided A religious ceremony with a good-faith estimated value of $40.00.",
                receipt.Statement,
                StringComparison.Ordinal);
            Assert.NotNull(receipt.QuidProQuoResult);
            Assert.True(receipt.QuidProQuoResult.DisclosureRequired);
        }

        /// <summary>Proves every required argument is checked, so no receipt is built from a null.</summary>
        [Fact]
        public void Build_NullArguments_Throw()
        {
            Organization organization = Organization(false);
            Donor donor = Donor();
            Gift gift = CashGift(10000L, new List<GiftBenefit>());
            ReceiptOptions options = Options(new DateOnly(2027, 1, 15), null);

            Assert.Throws<ArgumentNullException>(() => ReceiptBuilder.Build(null!, donor, gift, options));
            Assert.Throws<ArgumentNullException>(() => ReceiptBuilder.Build(organization, null!, gift, options));
            Assert.Throws<ArgumentNullException>(() => ReceiptBuilder.Build(organization, donor, null!, options));
            Assert.Throws<ArgumentNullException>(() => ReceiptBuilder.Build(organization, donor, gift, null!));
        }

        /// <summary>Proves the numbering advances once per receipt and stays under the caller's prefix.</summary>
        [Fact]
        public void Build_NumberingAdvances()
        {
            Organization organization = Organization(false);
            Donor donor = Donor();
            Gift gift = CashGift(12500L, new List<GiftBenefit>());
            ReceiptOptions options = Options(new DateOnly(2027, 1, 15), null);

            string first = ReceiptBuilder.Build(organization, donor, gift, options).ReceiptNumber;
            string second = ReceiptBuilder.Build(organization, donor, gift, options).ReceiptNumber;

            Assert.Equal("R-000001", first);
            Assert.Equal("R-000002", second);
        }

        /// <summary>
        /// Proves the receipt statement of a disclosed quid pro quo gift holds the goods-or-services sentence and then
        /// the Publication 1771 disclosure, so the donor reads the split without a second document.
        /// </summary>
        [Fact]
        public void Build_QuidProQuo_StatementHasBothSentences()
        {
            List<GiftBenefit> benefits = new List<GiftBenefit> { new GiftBenefit("A concert ticket", 4000L, false, false) };

            Receipt receipt = ReceiptBuilder.Build(
                Organization(false),
                Donor(),
                CashGift(10000L, benefits),
                Options(new DateOnly(2027, 1, 15), null));

            string goods = "In exchange for this contribution, the organization provided A concert ticket with a good-faith estimated value of $40.00.";
            string disclosure = "The amount of the contribution deductible for federal income tax purposes is limited to the excess of $100.00 over the value of goods or services provided, $40.00.";

            Assert.Equal(goods + " " + disclosure, receipt.Statement);
            Assert.Equal(ReceiptPath.QuidProQuo, receipt.Path);
        }

        /// <summary>Proves a religious organization with only intangible religious benefits gets the Publication 1771 statement.</summary>
        [Fact]
        public void Build_ReligiousIntangibleOnly_UsesReligiousStatement()
        {
            List<GiftBenefit> benefits = new List<GiftBenefit> { new GiftBenefit("A religious ceremony", null, false, true) };

            Receipt receipt = ReceiptBuilder.Build(
                Organization(true),
                Donor(),
                CashGift(30000L, benefits),
                Options(new DateOnly(2027, 1, 15), null));

            Assert.Equal(ReceiptPath.Standard, receipt.Path);
            Assert.Equal(StatementTexts.Pub1771.IntangibleReligiousBenefits, receipt.Statement);
        }

        /// <summary>Proves two builds with the same fixed clock and numbering produce byte-identical JSON.</summary>
        [Fact]
        public void Build_SameInputs_ToJsonIsByteIdentical()
        {
            Organization organization = Organization(false);
            Donor donor = Donor();
            Gift gift = CashGift(30000L, new List<GiftBenefit> { new GiftBenefit("A concert ticket", 4000L, false, false) });

            Receipt first = ReceiptBuilder.Build(organization, donor, gift, Options(new DateOnly(2027, 1, 15), null));
            Receipt second = ReceiptBuilder.Build(organization, donor, gift, Options(new DateOnly(2027, 1, 15), null));

            Assert.Equal(first.ToJson(), second.ToJson());
            Assert.Equal(System.Text.Encoding.UTF8.GetBytes(first.ToJson()), System.Text.Encoding.UTF8.GetBytes(second.ToJson()));
        }

        /// <summary>
        /// Proves a 100.00 gift with a 40.00 concert ticket is routed to the quid pro quo path and carries the computed
        /// split, so the receipt and the rule agree.
        /// </summary>
        [Fact]
        public void Build_TicketBenefit_RoutesToQuidProQuo()
        {
            List<GiftBenefit> benefits = new List<GiftBenefit> { new GiftBenefit("A concert ticket", 4000L, false, false) };

            Receipt receipt = ReceiptBuilder.Build(
                Organization(false),
                Donor(),
                CashGift(10000L, benefits),
                Options(new DateOnly(2027, 1, 15), null));

            Assert.Equal(ReceiptPath.QuidProQuo, receipt.Path);
            Assert.NotNull(receipt.QuidProQuoResult);
            Assert.Equal(6000L, receipt.QuidProQuoResult.DeductibleMinor);
            Assert.Contains(
                "In exchange for this contribution, the organization provided A concert ticket with a good-faith estimated value of $40.00.",
                receipt.Statement,
                StringComparison.Ordinal);
        }

        /// <summary>Proves the JSON names, enum casing, dates and indentation are the agreed wire form.</summary>
        [Fact]
        public void Build_ToJson_UsesCamelCaseAndStrings()
        {
            Receipt receipt = ReceiptBuilder.Build(
                Organization(false),
                Donor(),
                CashGift(30000L, new List<GiftBenefit>()),
                Options(new DateOnly(2027, 1, 15), null));

            string json = receipt.ToJson();

            Assert.Contains("\"receiptNumber\": \"R-000001\"", json);
            Assert.Contains("\"issuedOn\": \"2027-01-15\"", json);
            Assert.Contains("\"giftDate\": \"2026-12-01\"", json);
            Assert.Contains("\"acknowledgment\": \"required\"", json);
            Assert.Contains("\"path\": \"standard\"", json);
            Assert.Contains("\"quidProQuoResult\": null", json);
            Assert.Contains("\"findings\": []", json);
        }

        /// <summary>Proves a gift acknowledged to the wrong donor is an argument error, not a receipt.</summary>
        [Fact]
        public void Build_WrongDonor_Throws()
        {
            Donor otherDonor = new Donor("donor-2", "Other Donor", "Donor", Address(), new List<string>(), null);

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => ReceiptBuilder.Build(Organization(false), otherDonor, CashGift(10000L, new List<GiftBenefit>()), Options(new DateOnly(2027, 1, 15), null)));

            Assert.Equal("Gift gift-1 belongs to donor donor-1, not donor-2.", error.Message);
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

        /// <summary>Builds receipt options.</summary>
        /// <param name="issuedOn">The issue date.</param>
        /// <param name="donorFilingDeadline">The donor filing deadline, or null.</param>
        /// <returns>The options.</returns>
        private static ReceiptOptions Options(DateOnly issuedOn, DateOnly? donorFilingDeadline)
        {
            return new ReceiptOptions(
                StatementTexts.Pub1771,
                new FixedClock(issuedOn),
                new InMemoryReceiptNumbering("R-", 1L),
                donorFilingDeadline);
        }

        /// <summary>Builds a test organization.</summary>
        /// <param name="isReligiousOrg">Whether it is a religious organization.</param>
        /// <returns>The organization.</returns>
        private static Organization Organization(bool isReligiousOrg)
        {
            return new Organization("Example Charity", "12-3456789", Address(), isReligiousOrg, null, null);
        }
    }
}
