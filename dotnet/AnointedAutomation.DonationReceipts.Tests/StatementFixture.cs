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
}
