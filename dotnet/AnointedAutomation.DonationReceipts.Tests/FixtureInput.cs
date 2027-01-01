// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;
using AnointedAutomation.DonationReceipts.Abstractions;
using AnointedAutomation.DonationReceipts.Receipts;
using AnointedAutomation.DonationReceipts.Rules;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// One fixture case: the models read from <c>input.json</c> and the output files the stack must produce for them.
    /// Every render builds fresh options, so a second render is a second build from the same inputs.
    /// </summary>
    internal abstract class FixtureInput
    {
        /// <summary>Creates a fixture case.</summary>
        /// <param name="caseName">The case folder name.</param>
        /// <param name="donors">The donors of the case.</param>
        /// <param name="gifts">The gifts of the case.</param>
        protected FixtureInput(string caseName, IReadOnlyList<Donor> donors, IReadOnlyList<Gift> gifts)
        {
            CaseName = caseName;
            Donors = donors;
            Gifts = gifts;
        }

        /// <summary>The case folder name.</summary>
        internal string CaseName { get; }

        /// <summary>The donors of the case, in the order the file lists them.</summary>
        internal IReadOnlyList<Donor> Donors { get; }

        /// <summary>The gifts of the case, in the order the file lists them.</summary>
        internal IReadOnlyList<Gift> Gifts { get; }

        /// <summary>
        /// The expected output files this stack produces today, in the order they must be produced. A case whose
        /// expected file lands with a later issue has none here.
        /// </summary>
        internal abstract IReadOnlyList<string> OutputFileNames { get; }

        /// <summary>
        /// The expected output files that are stored for a later issue and are not produced by this stack yet: the
        /// template files wait for #830 and the statement files wait for #831. They are checked for presence only until
        /// the code that produces them lands.
        /// </summary>
        internal abstract IReadOnlyList<string> PendingOutputFileNames { get; }

        /// <summary>Copies a list in a seeded random order.</summary>
        /// <param name="items">The items to shuffle.</param>
        /// <param name="random">The seeded shuffle source.</param>
        /// <returns>A new list with the same items.</returns>
        /// <typeparam name="TItem">The list element type.</typeparam>
        protected static IReadOnlyList<TItem> Shuffle<TItem>(IReadOnlyList<TItem> items, Random random)
        {
            List<TItem> copy = new List<TItem>(items);
            for (int i = copy.Count - 1; i > 0; i--)
            {
                int swapWith = random.Next(i + 1);
                TItem held = copy[i];
                copy[i] = copy[swapWith];
                copy[swapWith] = held;
            }

            return copy;
        }

        /// <summary>Builds one output file the stack produces today.</summary>
        /// <param name="fileName">The output file name, one of <see cref="OutputFileNames"/>.</param>
        /// <returns>The exact text the stack must produce.</returns>
        internal abstract string Render(string fileName);

        /// <summary>Copies the case with its donor and gift lists in another order.</summary>
        /// <param name="random">The seeded shuffle source.</param>
        /// <returns>The same case with shuffled input.</returns>
        internal abstract FixtureInput Shuffled(Random random);
    }

    /// <summary>
    /// A <c>receipt</c> case: one organization, one donor and one gift become one acknowledgment. The expected receipt
    /// JSON is compared byte for byte; the expected HTML and plain text are stored for #830, which renders them.
    /// </summary>
    internal sealed class ReceiptFixture : FixtureInput
    {
        private static readonly string[] Outputs = { FixtureLoader.ReceiptJsonOutput };

        private static readonly string[] Pending =
        {
            FixtureLoader.ReceiptHtmlOutput,
            FixtureLoader.ReceiptTextOutput
        };
        private readonly DateOnly _clock;
        private readonly DateOnly? _donorFilingDeadline;
        private readonly long _start;

        private readonly Organization _organization;
        private readonly string _prefix;

        /// <summary>Creates a receipt case.</summary>
        /// <param name="caseName">The case folder name.</param>
        /// <param name="organization">The charity that issues the acknowledgment.</param>
        /// <param name="donors">The donors; a receipt case has exactly one.</param>
        /// <param name="gifts">The gifts; a receipt case has exactly one.</param>
        /// <param name="issue">Clock, numbering prefix, starting number and optional filing deadline.</param>
        internal ReceiptFixture(
            string caseName,
            Organization organization,
            IReadOnlyList<Donor> donors,
            IReadOnlyList<Gift> gifts,
            (DateOnly Clock, string Prefix, long Start, DateOnly? Deadline) issue)
            : base(caseName, donors, gifts)
        {
            if (donors.Count != 1)
            {
                throw new ArgumentException(
                    "Receipt case " + caseName + " needs exactly one donor, not " + donors.Count + ".",
                    nameof(donors));
            }

            if (gifts.Count != 1)
            {
                throw new ArgumentException(
                    "Receipt case " + caseName + " needs exactly one gift, not " + gifts.Count + ".",
                    nameof(gifts));
            }

            _organization = organization;
            _clock = issue.Clock;
            _prefix = issue.Prefix;
            _start = issue.Start;
            _donorFilingDeadline = issue.Deadline;
        }

        /// <summary>The one expected output file this stack produces, <c>receipt.json</c>.</summary>
        internal override IReadOnlyList<string> OutputFileNames { get { return Outputs; } }

        /// <summary>
        /// The expected <c>receipt.html</c> and <c>receipt.txt</c>, stored for the template that lands with #830.
        /// </summary>
        internal override IReadOnlyList<string> PendingOutputFileNames { get { return Pending; } }

        /// <summary>Builds the expected receipt JSON of the case.</summary>
        /// <param name="fileName">Must be <c>receipt.json</c>.</param>
        /// <returns>The receipt JSON.</returns>
        /// <exception cref="ArgumentException">The file name is not an output this stack produces yet.</exception>
        internal override string Render(string fileName)
        {
            if (string.Equals(fileName, FixtureLoader.ReceiptJsonOutput, StringComparison.Ordinal))
            {
                return Build().ToJson() + "\n";
            }

            throw new ArgumentException(
                "Receipt case " + CaseName + " has no output file " + fileName + " yet; see PendingOutputFileNames.",
                nameof(fileName));
        }

        /// <summary>Copies the case with its donor and gift lists shuffled; one item in each leaves it unchanged.</summary>
        /// <param name="random">The seeded shuffle source.</param>
        /// <returns>The same case with shuffled input.</returns>
        internal override FixtureInput Shuffled(Random random)
        {
            return new ReceiptFixture(
                CaseName,
                _organization,
                Shuffle(Donors, random),
                Shuffle(Gifts, random),
                (_clock, _prefix, _start, _donorFilingDeadline));
        }

        /// <summary>Builds the receipt described by the fixture.</summary>
        /// <returns>The receipt.</returns>
        private Receipt Build()
        {
            ReceiptOptions options = new ReceiptOptions(
                StatementTexts.Pub1771,
                new FixedClock(_clock),
                new InMemoryReceiptNumbering(_prefix, _start),
                _donorFilingDeadline);
            return ReceiptBuilder.Build(_organization, Donors[0], Gifts[0], options);
        }
    }

    /// <summary>
    /// A <c>statement</c> case: one organization, several donors and their gifts become one year-end statement per
    /// household. The expected list is <c>statements.json</c> plus <c>statement-{householdId}.html</c> and
    /// <c>statement-{householdId}.txt</c> for every household; all of them wait for #831 and #830, which produce them.
    /// </summary>
    internal class StatementFixture : FixtureInput
    {
        private static readonly string[] NoOutputs = new string[0];
        private readonly DateOnly _clock;
        private readonly DateOnly? _donorFilingDeadline;
        private readonly long _start;
        private readonly int _year;
        private readonly HouseholdOptions _householdOptions;

        private readonly Organization _organization;
        private readonly string _prefix;

        /// <summary>Creates a statement case.</summary>
        /// <param name="caseName">The case folder name.</param>
        /// <param name="organization">The charity that issues the statements.</param>
        /// <param name="donors">The donors to group into households.</param>
        /// <param name="gifts">The gifts to consider; gifts outside the year are left out.</param>
        /// <param name="year">The calendar year the statements cover.</param>
        /// <param name="issue">Clock, numbering prefix, starting number and optional filing deadline.</param>
        /// <param name="householdOptions">The grouping rules from the input file.</param>
        internal StatementFixture(
            string caseName,
            Organization organization,
            IReadOnlyList<Donor> donors,
            IReadOnlyList<Gift> gifts,
            int year,
            (DateOnly Clock, string Prefix, long Start, DateOnly? Deadline) issue,
            HouseholdOptions householdOptions)
            : base(caseName, donors, gifts)
        {
            _organization = organization;
            _year = year;
            _clock = issue.Clock;
            _prefix = issue.Prefix;
            _start = issue.Start;
            _donorFilingDeadline = issue.Deadline;
            _householdOptions = householdOptions;
        }

        /// <summary>The statement outputs wait for #831, so this stack produces none of them yet.</summary>
        internal override IReadOnlyList<string> OutputFileNames { get { return NoOutputs; } }

        /// <summary>
        /// The expected <c>statements.json</c>, then <c>statement-{householdId}.html</c> and
        /// <c>statement-{householdId}.txt</c> for every household of the case.
        /// </summary>
        internal override IReadOnlyList<string> PendingOutputFileNames { get { return PendingOutputs(); } }

        /// <summary>The expected files of the case, in the order the spec names them.</summary>
        /// <returns><c>statements.json</c> then each household's HTML and plain text.</returns>
        protected virtual IReadOnlyList<string> PendingOutputs()
        {
            HouseholdResult households = HouseholdResolver.Resolve(Donors, _householdOptions);
            List<string> outputs = new List<string>(1 + (households.Households.Count * 2));
            outputs.Add(FixtureLoader.StatementsJsonOutput);
            for (int i = 0; i < households.Households.Count; i++)
            {
                string householdId = households.Households[i].Id;
                outputs.Add(FixtureLoader.StatementHtmlOutput(householdId));
                outputs.Add(FixtureLoader.StatementTextOutput(householdId));
            }

            return outputs;
        }

        /// <summary>Builds one expected output file of the case.</summary>
        /// <param name="fileName">A file name from <see cref="PendingOutputFileNames"/>.</param>
        /// <returns>The exact text the stack must produce once #831 lands.</returns>
        /// <exception cref="InvalidOperationException">The statement builder is not in this stack yet.</exception>
        internal override string Render(string fileName)
        {
            throw new InvalidOperationException(
                "Statement case " + CaseName + " builds its output with #831; file " + fileName + " is stored only.");
        }

        /// <summary>Copies the case with its donor and gift lists shuffled.</summary>
        /// <param name="random">The seeded shuffle source.</param>
        /// <returns>The same case with shuffled input.</returns>
        internal override FixtureInput Shuffled(Random random)
        {
            return new StatementFixture(
                CaseName,
                _organization,
                Shuffle(Donors, random),
                Shuffle(Gifts, random),
                _year,
                (_clock, _prefix, _start, _donorFilingDeadline),
                _householdOptions);
        }
    }

    /// <summary>
    /// The 2,000 gift year. Its input is a fixed loop in test code, not a 2,000 entry file, and only its expected
    /// <c>statements.json</c> is stored: the HTML and plain text of a 2,000 line statement are covered by the two
    /// smaller statement cases.
    /// </summary>
    internal sealed class TwoThousandGiftFixture : StatementFixture
    {
        private static readonly string[] Outputs = { FixtureLoader.StatementsJsonOutput };

        /// <summary>Creates the generated fixture of two thousand gifts.</summary>
        /// <param name="caseName">The fixture case name.</param>
        internal TwoThousandGiftFixture(string caseName)
            : base(
                caseName,
                BuildOrganization(),
                BuildDonors(),
                BuildGifts(),
                2026,
                (new DateOnly(2027, 1, 15), "R-", 1L, null),
                new HouseholdOptions(false, false, false, new List<(string, string)>()))
        {
        }

        /// <summary>The expected output files of the case: its JSON only, because the HTML and plain text wait for #830.</summary>
        internal override IReadOnlyList<string> PendingOutputFileNames { get { return Outputs; } }

        /// <summary>The generated case has no stored input and no produced output until #831.</summary>
        /// <returns>The one stored expected file name.</returns>
        protected override IReadOnlyList<string> PendingOutputs()
        {
            return Outputs;
        }

        /// <summary>Builds the donors of the generated fixture.</summary>
        /// <returns>The donors.</returns>
        private static IReadOnlyList<Donor> BuildDonors()
        {
            PostalAddress address = new PostalAddress("1 Example Way", null, "Exampleville", "EX", "00000", "US");
            return new List<Donor>
            {
                new Donor("donor-1", "Example Donor", "Donor", address, new List<string>(), null)
            };
        }

        /// <summary>Builds two thousand generated gifts.</summary>
        /// <returns>The gifts.</returns>
        private static IReadOnlyList<Gift> BuildGifts()
        {
            DateOnly firstDay = new DateOnly(2026, 1, 1);
            List<Gift> gifts = new List<Gift>(2000);
            for (int i = 1; i <= 2000; i++)
            {
                gifts.Add(new Gift(
                    "g" + i.ToString("D4", System.Globalization.CultureInfo.InvariantCulture),
                    "donor-1",
                    firstDay.AddDays((i - 1) % 365),
                    (GiftKind.Cash, 1000L + i, "USD"),
                    (null, NonCashCategory.None),
                    null,
                    new List<GiftBenefit>()));
            }

            return gifts;
        }

        /// <summary>Builds the organization of the generated fixture.</summary>
        /// <returns>The organization.</returns>
        private static Organization BuildOrganization()
        {
            PostalAddress address = new PostalAddress("1 Example Way", null, "Exampleville", "EX", "00000", "US");
            return new Organization("Example Charity", "12-3456789", address, false, null, null);
        }
    }
}
