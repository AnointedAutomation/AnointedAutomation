// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.DonationReceipts;
using AnointedAutomation.DonationReceipts.Abstractions;
using AnointedAutomation.DonationReceipts.Receipts;
using AnointedAutomation.DonationReceipts.Rules;
using AnointedAutomation.DonationReceipts.Statements;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// Covers #831: the year-end statement totals one donor's gifts for one year, keeps a line per gift with its
    /// acknowledgment wording, and reports what staff should fix.
    /// </summary>
    public class YearEndStatementTests
    {
        private static PostalAddress Address()
        {
            return new PostalAddress("1 Example Way", null, "Exampleville", "EX", "00000", "US");
        }

        private static Organization Organization()
        {
            return new Organization("Example Charity", "12-3456789", Address(), false, null, null);
        }

        private static Donor Donor(string id)
        {
            return new Donor(id, "Example Donor", "Donor", Address(), new List<string>(), null);
        }

        private static Receipt Receipt(string number, string donorId, DateOnly giftDate, long? amountMinor, string? description)
        {
            GiftKind kind = amountMinor.HasValue ? GiftKind.Cash : GiftKind.NonCash;
            Gift gift = new Gift(
                "gift-" + number,
                donorId,
                giftDate,
                kind,
                amountMinor,
                "USD",
                description,
                amountMinor.HasValue ? NonCashCategory.None : NonCashCategory.Property,
                null,
                new List<GiftBenefit>());
            Donor donor = Donor(donorId);
            return ReceiptBuilder.Build(
                Organization(),
                donor,
                gift,
                new ReceiptOptions(
                    StatementTexts.Pub1771,
                    new FixedClock(giftDate),
                    new FixedNumbering(number),
                    null));
        }

        /// <summary>Proves three gifts in the year total their cash and keep one line each in date order.</summary>
        [Fact]
        public void Build_SumsCashAndOrdersLines()
        {
            List<Receipt> receipts = new List<Receipt>
            {
                Receipt("R-3", "donor-1", new DateOnly(2026, 12, 20), 10000L, null),
                Receipt("R-1", "donor-1", new DateOnly(2026, 3, 1), 12500L, null),
                Receipt("R-2", "donor-1", new DateOnly(2026, 6, 15), 5000L, null)
            };

            YearEndStatement statement = YearEndStatementBuilder.Build(Organization(), Donor("donor-1"), receipts, 2026);

            Assert.Equal(27500L, statement.TotalCashMinor);
            Assert.Equal(0, statement.NonCashGiftCount);
            Assert.Equal(3, statement.Lines.Count);
            Assert.Equal("R-1", statement.Lines[0].ReceiptNumber);
            Assert.Equal("R-2", statement.Lines[1].ReceiptNumber);
            Assert.Equal("R-3", statement.Lines[2].ReceiptNumber);
            Assert.Empty(statement.Findings);
        }

        /// <summary>Proves a non-cash gift is listed with its description, adds no total and is counted apart.</summary>
        [Fact]
        public void Build_NonCashGift_AddsNoTotal()
        {
            List<Receipt> receipts = new List<Receipt>
            {
                Receipt("R-1", "donor-1", new DateOnly(2026, 4, 1), 12500L, null),
                Receipt("R-2", "donor-1", new DateOnly(2026, 5, 1), null, "A used piano")
            };

            YearEndStatement statement = YearEndStatementBuilder.Build(Organization(), Donor("donor-1"), receipts, 2026);

            Assert.Equal(12500L, statement.TotalCashMinor);
            Assert.Equal(1, statement.NonCashGiftCount);
            Assert.Equal(2, statement.Lines.Count);
            Assert.Equal("Property: A used piano", statement.Lines[1].NonCashDescription);
            Assert.Null(statement.Lines[1].AmountMinor);
        }

        /// <summary>Proves every line carries the goods-or-services statement the receipt carried.</summary>
        [Fact]
        public void Build_EachLineKeepsItsStatement()
        {
            List<GiftBenefit> benefits = new List<GiftBenefit> { new GiftBenefit("A concert ticket", 4000L, false, false) };
            Gift gift = new Gift(
                "gift-1",
                "donor-1",
                new DateOnly(2026, 9, 9),
                GiftKind.Cash,
                10000L,
                "USD",
                null,
                NonCashCategory.None,
                null,
                benefits);
            Receipt receipt = ReceiptBuilder.Build(
                Organization(),
                Donor("donor-1"),
                gift,
                new ReceiptOptions(
                    StatementTexts.Pub1771,
                    new FixedClock(new DateOnly(2026, 9, 10)),
                    new FixedNumbering("R-1"),
                    null));

            YearEndStatement statement = YearEndStatementBuilder.Build(Organization(), Donor("donor-1"), new List<Receipt> { receipt }, 2026);

            Assert.Equal(receipt.Statement, statement.Lines[0].Statement);
            Assert.Equal(6000L, receipt.QuidProQuoResult!.DeductibleMinor);
        }

        /// <summary>Proves a receipt from another year is left out and reported as a note instead of being counted.</summary>
        [Fact]
        public void Build_GiftOutsideTheYear_IsReportedNotCounted()
        {
            List<Receipt> receipts = new List<Receipt>
            {
                Receipt("R-1", "donor-1", new DateOnly(2026, 4, 1), 12500L, null),
                Receipt("R-2", "donor-1", new DateOnly(2025, 12, 31), 99900L, null)
            };

            YearEndStatement statement = YearEndStatementBuilder.Build(Organization(), Donor("donor-1"), receipts, 2026);

            Assert.Equal(12500L, statement.TotalCashMinor);
            Assert.Single(statement.Lines);
            ReceiptFinding finding = Assert.Single(statement.Findings);
            Assert.Equal("statement.gift-outside-year", finding.Code);
            Assert.Equal(ReceiptSeverity.Info, finding.Severity);
            Assert.Equal("gift-R-2", finding.SubjectId);
        }

        /// <summary>Proves a repeated receipt number is an error, because one number may not cover two gifts.</summary>
        [Fact]
        public void Build_DuplicateReceiptNumber_IsAnError()
        {
            List<Receipt> receipts = new List<Receipt>
            {
                Receipt("R-1", "donor-1", new DateOnly(2026, 4, 1), 12500L, null),
                Receipt("R-1", "donor-1", new DateOnly(2026, 5, 1), 5000L, null)
            };

            YearEndStatement statement = YearEndStatementBuilder.Build(Organization(), Donor("donor-1"), receipts, 2026);

            ReceiptFinding finding = Assert.Single(statement.Findings);
            Assert.Equal("statement.duplicate-receipt", finding.Code);
            Assert.Equal(ReceiptSeverity.Error, finding.Severity);
            Assert.Equal(2, statement.Lines.Count);
        }

        /// <summary>Proves a donor with no gift in the year fails fast instead of producing an empty statement.</summary>
        [Fact]
        public void Build_NoGiftInTheYear_Throws()
        {
            List<Receipt> receipts = new List<Receipt> { Receipt("R-1", "donor-1", new DateOnly(2025, 4, 1), 12500L, null) };

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => YearEndStatementBuilder.Build(Organization(), Donor("donor-1"), receipts, 2026));

            Assert.Equal("Donor donor-1 has no receipt in 2026, so there is no statement to build.", error.Message);
        }

        /// <summary>Proves a receipt acknowledged to another donor is an argument error, not a statement line.</summary>
        [Fact]
        public void Build_ReceiptOfAnotherDonor_Throws()
        {
            List<Receipt> receipts = new List<Receipt> { Receipt("R-1", "donor-2", new DateOnly(2026, 4, 1), 12500L, null) };

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => YearEndStatementBuilder.Build(Organization(), Donor("donor-1"), receipts, 2026));

            Assert.StartsWith("Receipt R-1 belongs to donor donor-2, not donor-1.", error.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves an impossible year and a null argument are rejected before any statement is built.</summary>
        [Fact]
        public void Build_BadArguments_Throw()
        {
            List<Receipt> receipts = new List<Receipt> { Receipt("R-1", "donor-1", new DateOnly(2026, 4, 1), 12500L, null) };

            Assert.Throws<ArgumentOutOfRangeException>(() => YearEndStatementBuilder.Build(Organization(), Donor("donor-1"), receipts, 1899));
            Assert.Throws<ArgumentNullException>(() => YearEndStatementBuilder.Build(null!, Donor("donor-1"), receipts, 2026));
            Assert.Throws<ArgumentNullException>(() => YearEndStatementBuilder.Build(Organization(), null!, receipts, 2026));
            Assert.Throws<ArgumentNullException>(() => YearEndStatementBuilder.Build(Organization(), Donor("donor-1"), null!, 2026));
        }

        /// <summary>Proves the JSON uses camelCase names, string enums and dates, and is byte-identical twice.</summary>
        [Fact]
        public void ToJson_UsesTheAgreedWireForm()
        {
            List<Receipt> receipts = new List<Receipt> { Receipt("R-1", "donor-1", new DateOnly(2026, 4, 1), 12500L, null) };

            YearEndStatement statement = YearEndStatementBuilder.Build(Organization(), Donor("donor-1"), receipts, 2026);
            string json = statement.ToJson();

            Assert.Contains("\"year\": 2026", json);
            Assert.Contains("\"organizationName\": \"Example Charity\"", json);
            Assert.Contains("\"donorName\": \"Example Donor\"", json);
            Assert.Contains("\"giftDate\": \"2026-04-01\"", json);
            Assert.Contains("\"totalCashMinor\": 12500", json);
            Assert.Contains("\"nonCashGiftCount\": 0", json);
            Assert.Contains("\"findings\": []", json);
            Assert.Equal(json, statement.ToJson());
        }

        /// <summary>A numbering that always answers the same receipt number, so a test names its own numbers.</summary>
        private sealed class FixedNumbering : AnointedAutomation.DonationReceipts.Abstractions.IReceiptNumbering
        {
            private readonly string _number;

            internal FixedNumbering(string number)
            {
                _number = number;
            }

            public string Next()
            {
                return _number;
            }
        }

        /// <summary>Proves the summary sentence names the donor, the organization and the year.</summary>
        [Fact]
        public void Build_StatementNamesDonorOrganizationAndYear()
        {
            List<Receipt> receipts = new List<Receipt> { Receipt("R-1", "donor-1", new DateOnly(2026, 4, 1), 12500L, null) };

            YearEndStatement statement = YearEndStatementBuilder.Build(Organization(), Donor("donor-1"), receipts, 2026);

            Assert.Equal(
                "This statement lists the gifts Example Donor made to Example Charity during 2026. Each line states what, if anything, was provided in exchange for that gift.",
                statement.Statement);
        }
    }
}
