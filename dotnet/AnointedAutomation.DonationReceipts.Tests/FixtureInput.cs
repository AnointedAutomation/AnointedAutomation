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

        /// <summary>The expected output files of the case, in the order they must be produced.</summary>
        internal abstract IReadOnlyList<string> OutputFileNames { get; }

        /// <summary>Builds one output file of the case.</summary>
        /// <param name="fileName">The output file name, one of <see cref="OutputFileNames"/>.</param>
        /// <returns>The exact text the stack must produce.</returns>
        internal abstract string Render(string fileName);

        /// <summary>Copies the case with its donor and gift lists in another order.</summary>
        /// <param name="random">The seeded shuffle source.</param>
        /// <returns>The same case with shuffled input.</returns>
        internal abstract FixtureInput Shuffled(Random random);

        /// <summary>Copies a list in a seeded random order.</summary>
        /// <param name="items">The items to shuffle.</param>
        /// <param name="random">The seeded shuffle source.</param>
        /// <returns>A new list with the same items.</returns>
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
    }

    /// <summary>
    /// A <c>receipt</c> case: one organization, one donor and one gift become one acknowledgment, and the expected
    /// output is its JSON. The clock, numbering and filing deadline come from the input file, so no test reads the
    /// machine clock.
    /// </summary>
    internal sealed class ReceiptFixture : FixtureInput
    {
        private static readonly string[] Outputs = { FixtureLoader.ReceiptOutput };

        private readonly Organization _organization;
        private readonly DateOnly _clock;
        private readonly string _prefix;
        private readonly long _start;
        private readonly DateOnly? _donorFilingDeadline;

        /// <summary>Creates a receipt case.</summary>
        /// <param name="caseName">The case folder name.</param>
        /// <param name="organization">The charity that issues the acknowledgment.</param>
        /// <param name="donors">The donors; a receipt case has exactly one.</param>
        /// <param name="gifts">The gifts; a receipt case has exactly one.</param>
        /// <param name="clock">The date the acknowledgment is issued on.</param>
        /// <param name="prefix">The receipt number prefix.</param>
        /// <param name="start">The first receipt number.</param>
        /// <param name="donorFilingDeadline">The donor's likely filing deadline, or null to switch the rule off.</param>
        internal ReceiptFixture(
            string caseName,
            Organization organization,
            IReadOnlyList<Donor> donors,
            IReadOnlyList<Gift> gifts,
            DateOnly clock,
            string prefix,
            long start,
            DateOnly? donorFilingDeadline)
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
            _clock = clock;
            _prefix = prefix;
            _start = start;
            _donorFilingDeadline = donorFilingDeadline;
        }

        /// <summary>The one expected output file, <c>receipt.json</c>.</summary>
        internal override IReadOnlyList<string> OutputFileNames { get { return Outputs; } }

        /// <summary>Builds the acknowledgment and returns its JSON plus one line feed.</summary>
        /// <param name="fileName">Must be <c>receipt.json</c>.</param>
        /// <returns>The receipt JSON.</returns>
        /// <exception cref="ArgumentException">The file name is not an output of a receipt case.</exception>
        internal override string Render(string fileName)
        {
            if (!string.Equals(fileName, FixtureLoader.ReceiptOutput, StringComparison.Ordinal))
            {
                throw new ArgumentException(
                    "Receipt case " + CaseName + " has no output file " + fileName + ".",
                    nameof(fileName));
            }

            ReceiptOptions options = new ReceiptOptions(
                StatementTexts.Pub1771,
                new FixedClock(_clock),
                new InMemoryReceiptNumbering(_prefix, _start),
                _donorFilingDeadline);
            Receipt receipt = ReceiptBuilder.Build(_organization, Donors[0], Gifts[0], options);
            return receipt.ToJson() + "\n";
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
                _clock,
                _prefix,
                _start,
                _donorFilingDeadline);
        }
    }

    /// <summary>
    /// A <c>households</c> case: the donor grouping rules run over the input and the expected output is the household
    /// listing. The listing is one line per household, <c>id:primary|memberId=Reason</c> for each member in order,
    /// then one line per finding as <c>[Severity] code: message (subjectId)</c>.
    /// </summary>
    internal sealed class HouseholdFixture : FixtureInput
    {
        private static readonly string[] Outputs = { FixtureLoader.HouseholdOutput };
        private static readonly Gift[] NoGifts = new Gift[0];

        private readonly HouseholdOptions _options;

        /// <summary>Creates a households case.</summary>
        /// <param name="caseName">The case folder name.</param>
        /// <param name="donors">The donors to group.</param>
        /// <param name="options">The grouping rules from the input file.</param>
        internal HouseholdFixture(string caseName, IReadOnlyList<Donor> donors, HouseholdOptions options)
            : base(caseName, donors, NoGifts)
        {
            _options = options;
        }

        /// <summary>The one expected output file, <c>households.txt</c>.</summary>
        internal override IReadOnlyList<string> OutputFileNames { get { return Outputs; } }

        /// <summary>Resolves the households and renders the listing.</summary>
        /// <param name="fileName">Must be <c>households.txt</c>.</param>
        /// <returns>The household listing.</returns>
        /// <exception cref="ArgumentException">The file name is not an output of a households case.</exception>
        internal override string Render(string fileName)
        {
            if (!string.Equals(fileName, FixtureLoader.HouseholdOutput, StringComparison.Ordinal))
            {
                throw new ArgumentException(
                    "Households case " + CaseName + " has no output file " + fileName + ".",
                    nameof(fileName));
            }

            HouseholdResult result = HouseholdResolver.Resolve(Donors, _options);
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < result.Households.Count; i++)
            {
                Household household = result.Households[i];
                builder.Append(household.Id).Append(':').Append(household.Primary.Id);
                for (int m = 0; m < household.Members.Count; m++)
                {
                    HouseholdMember member = household.Members[m];
                    builder.Append('|').Append(member.Donor.Id).Append('=').Append(member.Reason);
                }

                builder.Append('\n');
            }

            for (int i = 0; i < result.Findings.Count; i++)
            {
                builder.Append(result.Findings[i].ToString()).Append('\n');
            }

            return builder.ToString();
        }

        /// <summary>Copies the case with its donors shuffled.</summary>
        /// <param name="random">The seeded shuffle source.</param>
        /// <returns>The same case with shuffled input.</returns>
        internal override FixtureInput Shuffled(Random random)
        {
            return new HouseholdFixture(CaseName, Shuffle(Donors, random), _options);
        }
    }
}
