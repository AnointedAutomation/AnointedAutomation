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
}
