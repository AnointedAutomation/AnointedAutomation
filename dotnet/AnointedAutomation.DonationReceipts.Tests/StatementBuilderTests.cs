// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.DonationReceipts.Abstractions;
using AnointedAutomation.DonationReceipts.Rules;
using AnointedAutomation.DonationReceipts.Statements;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// Covers #831: one year-end giving statement per household, with the gifts of the calendar year in date then id
    /// order, the statement each gift needs, the totals and the findings, deterministically.
    /// </summary>
    public class StatementBuilderTests
    {

        /// <summary>
        /// Proves that an issue date after the donor's filing deadline warns on every required line: the two cash gifts
        /// at or over 250.00 and the non-cash gift, which is always required.
        /// </summary>
        [Fact]
        public void Build_AfterFilingDeadline_WarnsOnRequiredLines()
        {
            IReadOnlyList<YearEndStatement> statements = StatementBuilder.Build(
                Organization(),
                OneDonor(),
                FiveGifts(),
                2026,
                Options(new DateOnly(2027, 5, 1), new DateOnly(2027, 4, 15)));

            YearEndStatement statement = Assert.Single(statements);
            Assert.Equal(3, statement.Findings.Count);
            for (int i = 0; i < statement.Findings.Count; i++)
            {
                Assert.Equal("statement.over-250-without-acknowledgment", statement.Findings[i].Code);
                Assert.Equal(ReceiptSeverity.Warning, statement.Findings[i].Severity);
            }

            Assert.Equal("g0003", statement.Findings[0].SubjectId);
            Assert.Equal("g0004", statement.Findings[1].SubjectId);
            Assert.Equal("g0005", statement.Findings[2].SubjectId);
        }

        /// <summary>
        /// Proves a year of five gifts, one of them quid pro quo and one non-cash, produces the reviewed bytes: five
        /// lines, a 700.00 cash total, a 660.00 deductible total after the 40.00 reduction and one non-cash gift.
        /// </summary>
        [Fact]
        public void Build_FiveGifts_MatchesGolden()
        {
            IReadOnlyList<YearEndStatement> statements = StatementBuilder.Build(
                Organization(),
                OneDonor(),
                FiveGifts(),
                2026,
                Options(new DateOnly(2027, 1, 15), null));

            YearEndStatement statement = Assert.Single(statements);
            string golden = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Golden", "statement-5-gifts.json"));

            Assert.Equal(golden, statement.ToJson());
            Assert.Equal(5, statement.Lines.Count);
            Assert.Equal(70000L, statement.CashTotalMinor);
            Assert.Equal(66000L, statement.DeductibleTotalMinor);
            Assert.Equal(1, statement.NonCashCount);
            Assert.Equal(0, statement.ExcludedGiftCount);
            Assert.Empty(statement.Findings);
        }

        /// <summary>Proves a gift given on a leap day keeps its date and lands in that year.</summary>
        [Fact]
        public void Build_LeapDay_Included()
        {
            List<Gift> gifts = new List<Gift> { CashGift("g0001", new DateOnly(2024, 2, 29), 50000L) };

            IReadOnlyList<YearEndStatement> statements = StatementBuilder.Build(
                Organization(),
                OneDonor(),
                gifts,
                2024,
                Options(new DateOnly(2025, 1, 15), null));

            StatementLine line = Assert.Single(Assert.Single(statements).Lines);
            Assert.Equal(new DateOnly(2024, 2, 29), line.GiftDate);
            Assert.Equal(50000L, line.DeductibleMinor);
        }

        /// <summary>Proves two currencies in one household fail fast with a message that names both, sorted.</summary>
        [Fact]
        public void Build_MixedCurrencies_Throws()
        {
            List<Gift> gifts = new List<Gift>
            {
                CashGift("g0001", new DateOnly(2026, 1, 15), 5000L),
                new Gift("g0002", "donor-1", new DateOnly(2026, 2, 15), (GiftKind.Cash, 5000L, "EUR"), (null, NonCashCategory.None), null, new List<GiftBenefit>())
            };

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => StatementBuilder.Build(Organization(), OneDonor(), gifts, 2026, Options(new DateOnly(2027, 1, 15), null)));

            Assert.Equal("Statement for household hh-donor-1 mixes currencies EUR and USD.", error.Message);
        }

        /// <summary>Proves a household with no gifts still gets a statement, marked by one Info finding.</summary>
        [Fact]
        public void Build_NoGifts_InfoFinding()
        {
            IReadOnlyList<YearEndStatement> statements = StatementBuilder.Build(
                Organization(),
                OneDonor(),
                new List<Gift>(),
                2026,
                Options(new DateOnly(2027, 1, 15), null));

            YearEndStatement statement = Assert.Single(statements);
            Assert.Empty(statement.Lines);
            Assert.Equal(0L, statement.CashTotalMinor);
            ReceiptFinding finding = Assert.Single(statement.Findings);
            Assert.Equal("statement.no-gifts", finding.Code);
            Assert.Equal(ReceiptSeverity.Info, finding.Severity);
        }

        /// <summary>Proves a gift in a single foreign currency fails with the acknowledgment rule's message.</summary>
        [Fact]
        public void Build_NonUsdOnly_Throws()
        {
            List<Gift> gifts = new List<Gift>
            {
                new Gift("g0001", "donor-1", new DateOnly(2026, 1, 15), (GiftKind.Cash, 5000L, "EUR"), (null, NonCashCategory.None), null, new List<GiftBenefit>())
            };

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => StatementBuilder.Build(Organization(), OneDonor(), gifts, 2026, Options(new DateOnly(2027, 1, 15), null)));

            Assert.Equal("Gift g0001 currency EUR is not USD; IRS receipt rules apply to USD only.", error.Message);
        }

        /// <summary>Proves every required argument is checked, so no statement is built from a null.</summary>
        [Fact]
        public void Build_NullArguments_Throw()
        {
            Organization organization = Organization();
            List<Donor> donors = OneDonor();
            List<Gift> gifts = new List<Gift>();
            StatementOptions options = Options(new DateOnly(2027, 1, 15), null);

            Assert.Throws<ArgumentNullException>(() => StatementBuilder.Build(null!, donors, gifts, 2026, options));
            Assert.Throws<ArgumentNullException>(() => StatementBuilder.Build(organization, null!, gifts, 2026, options));
            Assert.Throws<ArgumentNullException>(() => StatementBuilder.Build(organization, donors, null!, 2026, options));
            Assert.Throws<ArgumentNullException>(() => StatementBuilder.Build(organization, donors, gifts, 2026, null!));
        }

        /// <summary>Proves the same gifts in another order produce byte-identical JSON, so input order cannot leak out.</summary>
        [Fact]
        public void Build_ShuffledInput_ByteIdentical()
        {
            List<Gift> forwards = FiveGifts();
            List<Gift> backwards = new List<Gift>(forwards);
            backwards.Reverse();

            string first = Assert.Single(StatementBuilder.Build(Organization(), OneDonor(), forwards, 2026, Options(new DateOnly(2027, 1, 15), null))).ToJson();
            string second = Assert.Single(StatementBuilder.Build(Organization(), OneDonor(), backwards, 2026, Options(new DateOnly(2027, 1, 15), null))).ToJson();

            Assert.Equal(first, second);
            Assert.Equal(System.Text.Encoding.UTF8.GetBytes(first), System.Text.Encoding.UTF8.GetBytes(second));
        }

        /// <summary>Proves two builds of the same input are byte identical, because nothing reads the clock or a random value.</summary>
        [Fact]
        public void Build_TwiceSameInput_ByteIdentical()
        {
            StatementOptions options = Options(new DateOnly(2027, 1, 15), null);

            string first = Assert.Single(StatementBuilder.Build(Organization(), OneDonor(), FiveGifts(), 2026, options)).ToJson();
            string second = Assert.Single(StatementBuilder.Build(Organization(), OneDonor(), FiveGifts(), 2026, options)).ToJson();

            Assert.Equal(first, second);
        }

        /// <summary>
        /// Proves the currency of a household is judged across its members, not one member at a time: one donor giving
        /// dollars and another giving Canadian dollars is the mixed-currency message that names both.
        /// </summary>
        [Fact]
        public void Build_TwoDonorHouseholdMixedCurrencies_Throws()
        {
            List<Donor> donors = new List<Donor>
            {
                Donor("donor-1", "hh-family"),
                Donor("donor-2", "hh-family")
            };
            List<Gift> gifts = new List<Gift>
            {
                new Gift("g0001", "donor-1", new DateOnly(2026, 2, 1), (GiftKind.Cash, 10000L, "USD"), (null, NonCashCategory.None), null, new List<GiftBenefit>()),
                new Gift("g0002", "donor-2", new DateOnly(2026, 3, 1), (GiftKind.Cash, 25000L, "CAD"), (null, NonCashCategory.None), null, new List<GiftBenefit>())
            };

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => StatementBuilder.Build(Organization(), donors, gifts, 2026, Options(new DateOnly(2027, 1, 15), null)));

            Assert.Equal("Statement for household hh-family mixes currencies CAD and USD.", error.Message);
        }

        /// <summary>
        /// Proves a household of two donors receives one statement, with one member entry each and a combined total that
        /// is the sum of the two.
        /// </summary>
        [Fact]
        public void Build_TwoDonorHousehold_OneStatementCombinedTotal()
        {
            List<Donor> donors = new List<Donor>
            {
                Donor("donor-1", "hh-family"),
                Donor("donor-2", "hh-family")
            };
            List<Gift> gifts = new List<Gift>
            {
                new Gift("g0001", "donor-1", new DateOnly(2026, 2, 1), (GiftKind.Cash, 10000L, "USD"), (null, NonCashCategory.None), null, new List<GiftBenefit>()),
                new Gift("g0002", "donor-2", new DateOnly(2026, 3, 1), (GiftKind.Cash, 25000L, "USD"), (null, NonCashCategory.None), null, new List<GiftBenefit>())
            };

            IReadOnlyList<YearEndStatement> statements = StatementBuilder.Build(
                Organization(),
                donors,
                gifts,
                2026,
                Options(new DateOnly(2027, 1, 15), null));

            YearEndStatement statement = Assert.Single(statements);
            Assert.Equal("hh-family", statement.HouseholdId);
            Assert.Equal(2, statement.Members.Count);
            Assert.Equal("donor-1", statement.Members[0].DonorId);
            Assert.Equal(10000L, statement.Members[0].CashTotalMinor);
            Assert.Equal("donor-2", statement.Members[1].DonorId);
            Assert.Equal(25000L, statement.Members[1].CashTotalMinor);
            Assert.Equal(35000L, statement.CashTotalMinor);
            Assert.Equal(35000L, statement.DeductibleTotalMinor);
            Assert.Equal(2, statement.Lines.Count);
        }

        /// <summary>Proves a gift that names a donor the caller did not pass is an argument error, not a lost gift.</summary>
        [Fact]
        public void Build_UnknownDonor_Throws()
        {
            List<Gift> gifts = new List<Gift> { CashGift("g0001", new DateOnly(2026, 1, 15), 5000L) };

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => StatementBuilder.Build(Organization(), new List<Donor>(), gifts, 2026, Options(new DateOnly(2027, 1, 15), null)));

            Assert.Equal("Gift g0001 references unknown donor donor-1.", error.Message);
        }

        /// <summary>
        /// Proves the year is chosen by the gift's own date: a 2025 gift is left out and counted, and a 2026 gift stays
        /// in the statement with nothing lost.
        /// </summary>
        [Fact]
        public void Build_YearBoundary_SplitsCorrectly()
        {
            List<Gift> gifts = new List<Gift>
            {
                CashGift("g0001", new DateOnly(2025, 12, 31), 30000L),
                CashGift("g0002", new DateOnly(2026, 1, 1), 20000L)
            };

            IReadOnlyList<YearEndStatement> statements = StatementBuilder.Build(
                Organization(),
                OneDonor(),
                gifts,
                2026,
                Options(new DateOnly(2027, 1, 15), null));

            YearEndStatement statement = Assert.Single(statements);
            StatementLine line = Assert.Single(statement.Lines);
            Assert.Equal("g0002", line.GiftId);
            Assert.Equal(1, statement.ExcludedGiftCount);
            Assert.Equal(20000L, statement.CashTotalMinor);
        }
        /// <summary>Builds a test address.</summary>
        /// <returns>The address.</returns>
        private static PostalAddress Address()
        {
            return new PostalAddress("1 Example Way", null, "Exampleville", "EX", "00000", "US");
        }

        /// <summary>Builds a cash gift from the test donor.</summary>
        /// <param name="id">The gift id.</param>
        /// <param name="date">The gift date.</param>
        /// <param name="amountMinor">The amount in minor units.</param>
        /// <returns>The gift.</returns>
        private static Gift CashGift(string id, DateOnly date, long amountMinor)
        {
            return new Gift(id, "donor-1", date, (GiftKind.Cash, amountMinor, "USD"), (null, NonCashCategory.None), null, new List<GiftBenefit>());
        }

        /// <summary>Builds a test donor.</summary>
        /// <param name="id">The donor id.</param>
        /// <param name="householdId">The household id, or null.</param>
        /// <returns>The donor.</returns>
        private static Donor Donor(string id, string? householdId)
        {
            return new Donor(id, "Example Donor", "Donor", Address(), new List<string>(), householdId);
        }

        /// <summary>Builds five sample gifts, including one with a ticket benefit.</summary>
        /// <returns>The gifts.</returns>
        private static List<Gift> FiveGifts()
        {
            List<GiftBenefit> ticket = new List<GiftBenefit> { new GiftBenefit("A concert ticket", 4000L, false, false) };

            return new List<Gift>
            {
                CashGift("g0001", new DateOnly(2026, 1, 15), 5000L),
                new Gift("g0002", "donor-1", new DateOnly(2026, 3, 1), (GiftKind.Cash, 10000L, "USD"), (null, NonCashCategory.None), null, ticket),
                new Gift("g0003", "donor-1", new DateOnly(2026, 6, 10), (GiftKind.NonCash, null, "USD"), ("A used piano", NonCashCategory.Property), null, new List<GiftBenefit>()),
                CashGift("g0004", new DateOnly(2026, 9, 12), 30000L),
                new Gift("g0005", "donor-1", new DateOnly(2026, 12, 31), (GiftKind.Check, 25000L, "USD"), (null, NonCashCategory.None), null, new List<GiftBenefit>())
            };
        }

        /// <summary>Builds a list holding the single test donor.</summary>
        /// <returns>The donors.</returns>
        private static List<Donor> OneDonor()
        {
            return new List<Donor> { Donor("donor-1", null) };
        }

        /// <summary>Builds statement options.</summary>
        /// <param name="issuedOn">The issue date.</param>
        /// <param name="donorFilingDeadline">The donor filing deadline, or null.</param>
        /// <returns>The options.</returns>
        private static StatementOptions Options(DateOnly issuedOn, DateOnly? donorFilingDeadline)
        {
            return new StatementOptions(
                StatementTexts.Pub1771,
                new FixedClock(issuedOn),
                new HouseholdOptions(false, false, false, new List<(string, string)>()),
                donorFilingDeadline);
        }

        /// <summary>Builds a test organization.</summary>
        /// <returns>The organization.</returns>
        private static Organization Organization()
        {
            return new Organization("Example Charity", "12-3456789", Address(), false, null, null);
        }
    }
}
