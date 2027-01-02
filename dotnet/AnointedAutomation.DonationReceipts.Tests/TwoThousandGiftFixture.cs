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
    /// The 2,000 gift year. Its input is a fixed loop in test code, not a 2,000 entry file, and only its expected
    /// <c>statements.json</c> is stored: the HTML and plain text of a 2,000 line statement are covered by the two
    /// smaller statement cases.
    /// </summary>
    internal sealed class TwoThousandGiftFixture : StatementFixture
    {
        private static readonly string[] Outputs = { FixtureLoader.StatementsJsonOutput };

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

        private static IReadOnlyList<Donor> BuildDonors()
        {
            PostalAddress address = new PostalAddress("1 Example Way", null, "Exampleville", "EX", "00000", "US");
            return new List<Donor>
            {
                new Donor("donor-1", "Example Donor", "Donor", address, new List<string>(), null)
            };
        }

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

        private static Organization BuildOrganization()
        {
            PostalAddress address = new PostalAddress("1 Example Way", null, "Exampleville", "EX", "00000", "US");
            return new Organization("Example Charity", "12-3456789", address, false, null, null);
        }
    }
}
