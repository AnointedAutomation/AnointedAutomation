// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.DonationReceipts;
using AnointedAutomation.DonationReceipts.Abstractions;
using AnointedAutomation.DonationReceipts.Receipts;
using AnointedAutomation.DonationReceipts.Rules;
using AnointedAutomation.DonationReceipts.Statements;
using AnointedAutomation.DonationReceipts.Templates;

namespace AnointedAutomation.DonationReceipts.Example
{
    /// <summary>
    /// Prints one acknowledgment as HTML and one year-end statement as text, from fictional data only. It is the code
    /// the README quick start shows, so a reader can run it and compare.
    /// </summary>
    public static class Program
    {
        /// <summary>Runs the example.</summary>
        public static void Main()
        {
            PostalAddress address = new PostalAddress("1 Example Way", null, "Exampleville", "EX", "00000", "US");
            Organization organization = new Organization(
                "Example Community Fellowship",
                "00-0000000",
                address,
                false,
                "Pat Example",
                "Treasurer");
            Donor pat = new Donor("donor-1", "Pat Example", "Example", address, new List<string>(), "hh-example");
            Donor sam = new Donor("donor-2", "Sam Example", "Example", address, new List<string>(), "hh-example");

            ReceiptOptions options = new ReceiptOptions(
                StatementTexts.Pub1771,
                new FixedClock(new DateOnly(2027, 1, 15)),
                new InMemoryReceiptNumbering("R-", 1L),
                null);

            Gift cash = new Gift(
                "gift-1",
                pat.Id,
                new DateOnly(2026, 3, 1),
                GiftKind.Cash,
                12500L,
                "USD",
                null,
                NonCashCategory.None,
                "General fund",
                new List<GiftBenefit>());
            Gift ticket = new Gift(
                "gift-2",
                pat.Id,
                new DateOnly(2026, 9, 12),
                GiftKind.Cash,
                10000L,
                "USD",
                null,
                NonCashCategory.None,
                null,
                new List<GiftBenefit> { new GiftBenefit("A concert ticket", 4000L, false, false) });
            Gift piano = new Gift(
                "gift-3",
                sam.Id,
                new DateOnly(2026, 11, 4),
                GiftKind.NonCash,
                null,
                "USD",
                "A used upright piano",
                NonCashCategory.Property,
                null,
                new List<GiftBenefit>());

            Receipt cashReceipt = ReceiptBuilder.Build(organization, pat, cash, options);
            Receipt ticketReceipt = ReceiptBuilder.Build(organization, pat, ticket, options);
            ReceiptBuilder.Build(organization, sam, piano, options);

            HtmlReceiptTemplate template = new HtmlReceiptTemplate(TemplateSections.Default, "en");

            Console.WriteLine("== Acknowledgment " + cashReceipt.ReceiptNumber + " (HTML) ==");
            Console.WriteLine(template.RenderHtml(cashReceipt));

            YearEndStatement statement = YearEndStatementBuilder.Build(
                organization,
                pat,
                new List<Receipt> { cashReceipt, ticketReceipt },
                2026);
            Console.WriteLine("== Year-end statement for " + pat.DisplayName + " (text) ==");
            Console.WriteLine(template.RenderText(statement));
        }
    }
}
