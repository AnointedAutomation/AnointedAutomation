// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;
using AnointedAutomation.DonationReceipts;
using AnointedAutomation.DonationReceipts.Abstractions;
using AnointedAutomation.DonationReceipts.Formatting;
using AnointedAutomation.DonationReceipts.Receipts;
using AnointedAutomation.DonationReceipts.Rules;
using AnointedAutomation.DonationReceipts.Statements;

namespace AnointedAutomation.DonationReceipts.Example
{
    /// <summary>
    /// Prints one receipt as HTML and one year-end statement as text, from fictional data, so a reader sees what the kit
    /// produces before writing a line of their own. Nothing here is a real organization, person or EIN.
    /// </summary>
    internal static class Program
    {
        /// <summary>Runs the four cases: a cash receipt, a quid pro quo receipt, a non-cash receipt and a statement.</summary>
        private static void Main()
        {
            PostalAddress address = new PostalAddress("1 Example Way", null, "Exampleville", "EX", "00000", "US");
            Organization organization = new Organization(
                "Example Community Fellowship",
                "00-0000000",
                address,
                false,
                "Alex Example",
                "Treasurer");
            Donor pat = new Donor(
                "donor-1", "Pat Example", "Example", address, new List<string> { "pat@example.com" }, "household-1");
            Donor sam = new Donor(
                "donor-2", "Sam Example", "Example", address, new List<string> { "sam@example.com" }, "household-1");
            List<Donor> donors = new List<Donor> { pat, sam };

            List<Gift> gifts = new List<Gift>
            {
                new Gift(
                    "g-cash",
                    pat.Id,
                    new DateOnly(2026, 12, 1),
                    GiftKind.Cash,
                    25000L,
                    "USD",
                    null,
                    NonCashCategory.None,
                    "General fund",
                    new List<GiftBenefit>()),
                new Gift(
                    "g-quid-pro-quo",
                    sam.Id,
                    new DateOnly(2026, 6, 1),
                    GiftKind.Card,
                    10000L,
                    "USD",
                    null,
                    NonCashCategory.None,
                    "Spring benefit",
                    new List<GiftBenefit> { new GiftBenefit("A concert ticket", 4000L, false, false) }),
                new Gift(
                    "g-non-cash",
                    sam.Id,
                    new DateOnly(2026, 9, 15),
                    GiftKind.NonCash,
                    null,
                    "USD",
                    "A used upright piano",
                    NonCashCategory.Property,
                    null,
                    new List<GiftBenefit>()),
                new Gift(
                    "g-carried",
                    pat.Id,
                    new DateOnly(2025, 12, 31),
                    GiftKind.Check,
                    1000L,
                    "USD",
                    null,
                    NonCashCategory.None,
                    null,
                    new List<GiftBenefit>()),
            };

            // One numbering for the whole run, so the numbers read R-000001, R-000002 and so on.
            ReceiptOptions receiptOptions = new ReceiptOptions(
                StatementTexts.Pub1771,
                new FixedClock(new DateOnly(2027, 1, 15)),
                new InMemoryReceiptNumbering("R-", 1L),
                null);
            ExampleReceiptTemplate template = new ExampleReceiptTemplate();

            Console.WriteLine("== Cash receipt as HTML ==");
            Receipt cash = ReceiptBuilder.Build(organization, pat, gifts[0], receiptOptions);
            Console.WriteLine(template.RenderHtml(cash));

            Console.WriteLine("== Quid pro quo receipt ==");
            Receipt quidProQuo = ReceiptBuilder.Build(organization, sam, gifts[1], receiptOptions);
            QuidProQuoResult? split = quidProQuo.QuidProQuoResult;
            if (split == null)
            {
                throw new InvalidOperationException("A quid pro quo receipt must carry its split.");
            }

            Console.WriteLine(quidProQuo.Statement);
            Console.WriteLine("Deductible part: " + MoneyFormat.Usd(split.DeductibleMinor));

            Console.WriteLine("== Non-cash receipt ==");
            Receipt nonCash = ReceiptBuilder.Build(organization, sam, gifts[2], receiptOptions);
            Console.WriteLine("Description: " + nonCash.NonCashDescription);
            Console.WriteLine("Amount: " + (nonCash.AmountMinor.HasValue ? MoneyFormat.Usd(nonCash.AmountMinor.Value) : "none, the donor values the property"));

            Console.WriteLine("== Year-end statement as text ==");
            StatementOptions statementOptions = new StatementOptions(
                StatementTexts.Pub1771,
                new FixedClock(new DateOnly(2027, 1, 15)),
                new HouseholdOptions(false, false, false, new List<(string, string)>()),
                null);
            IReadOnlyList<YearEndStatement> statements = StatementBuilder.Build(
                organization, donors, gifts, 2026, statementOptions);
            Console.WriteLine(RenderStatementText(statements[0]));
        }

        /// <summary>
        /// Renders one year-end statement as the plain text of an email body. A real project uses its own wording; the
        /// data the text is built from is what <see cref="StatementBuilder"/> returns.
        /// </summary>
        /// <param name="statement">The statement to render.</param>
        /// <returns>The plain text.</returns>
        private static string RenderStatementText(YearEndStatement statement)
        {
            StringBuilder text = new StringBuilder();
            text.Append(statement.OrganizationName)
                .Append(" (EIN ")
                .Append(statement.OrganizationEin)
                .AppendLine(")");
            text.Append("Year-end giving statement for ")
                .Append(statement.Year.ToString(CultureInfo.InvariantCulture))
                .Append(", issued ")
                .Append(statement.IssuedOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                .AppendLine(".");
            for (int i = 0; i < statement.Lines.Count; i++)
            {
                StatementLine line = statement.Lines[i];
                text.Append(line.GiftDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                    .Append("  ")
                    .Append(line.GiftId.PadRight(16));
                if (line.AmountMinor.HasValue)
                {
                    text.Append(MoneyFormat.Usd(line.AmountMinor.Value));
                }
                else
                {
                    text.Append(line.NonCashDescription).Append(" (not valued)");
                }

                text.Append("  ").AppendLine(line.Statement);
            }

            text.Append("Cash total:      ").AppendLine(MoneyFormat.Usd(statement.CashTotalMinor));
            text.Append("Deductible total: ").AppendLine(MoneyFormat.Usd(statement.DeductibleTotalMinor));
            text.Append("Non-cash gifts:  ").AppendLine(statement.NonCashCount.ToString(CultureInfo.InvariantCulture));
            text.Append("Outside the year: ").AppendLine(statement.ExcludedGiftCount.ToString(CultureInfo.InvariantCulture));
            return text.ToString();
        }

        /// <summary>
        /// A small <see cref="IReceiptTemplate"/> for the example: one HTML document and one line of text. A real
        /// organization puts its letterhead and its own wording here; the rules are already decided by the builder.
        /// </summary>
        private sealed class ExampleReceiptTemplate : IReceiptTemplate
        {
            /// <summary>Renders the receipt as one HTML document.</summary>
            /// <param name="receipt">The receipt to render.</param>
            /// <returns>The HTML document.</returns>
            public string RenderHtml(Receipt receipt)
            {
                StringBuilder html = new StringBuilder();
                html.AppendLine("<!doctype html>");
                html.AppendLine("<html lang=\"en\">");
                html.Append("<head><meta charset=\"utf-8\"><title>Donation receipt ")
                    .Append(WebUtility.HtmlEncode(receipt.ReceiptNumber))
                    .AppendLine("</title></head>");
                html.AppendLine("<body>");
                html.Append("<h1>").Append(WebUtility.HtmlEncode(receipt.OrganizationName)).AppendLine("</h1>");
                html.Append("<p>EIN ").Append(WebUtility.HtmlEncode(receipt.OrganizationEin)).AppendLine("</p>");
                html.Append("<p>Receipt ").Append(WebUtility.HtmlEncode(receipt.ReceiptNumber))
                    .Append(" issued ").Append(receipt.IssuedOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                    .Append(" to ").Append(WebUtility.HtmlEncode(receipt.DonorName))
                    .Append(" for gift ").Append(WebUtility.HtmlEncode(receipt.GiftId))
                    .Append(" given on ").Append(receipt.GiftDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                    .AppendLine(".</p>");
                if (receipt.AmountMinor.HasValue)
                {
                    html.Append("<p>Amount ").Append(MoneyFormat.Usd(receipt.AmountMinor.Value)).AppendLine("</p>");
                }
                else
                {
                    html.Append("<p>Non-cash gift ").Append(WebUtility.HtmlEncode(receipt.NonCashDescription)).AppendLine("</p>");
                }

                html.Append("<p>").Append(WebUtility.HtmlEncode(receipt.Statement)).AppendLine("</p>");
                html.AppendLine("</body>");
                html.AppendLine("</html>");
                return html.ToString();
            }

            /// <summary>Renders the receipt as one line of plain text.</summary>
            /// <param name="receipt">The receipt to render.</param>
            /// <returns>The plain text.</returns>
            public string RenderText(Receipt receipt)
            {
                string amount = receipt.AmountMinor.HasValue
                    ? MoneyFormat.Usd(receipt.AmountMinor.Value)
                    : receipt.NonCashDescription + " (not valued)";
                return receipt.ReceiptNumber + " " + receipt.IssuedOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    + " " + receipt.DonorName + " " + amount + " " + receipt.Statement;
            }

            /// <summary>Renders the year-end statement as one HTML document.</summary>
            /// <param name="statement">The statement to render.</param>
            /// <returns>The HTML document.</returns>
            public string RenderHtml(YearEndStatement statement)
            {
                StringBuilder html = new StringBuilder();
                html.AppendLine("<!doctype html>");
                html.AppendLine("<html lang=\"en\">");
                html.Append("<head><meta charset=\"utf-8\"><title>Year-end giving statement ")
                    .Append(statement.Year.ToString(CultureInfo.InvariantCulture))
                    .AppendLine("</title></head>");
                html.AppendLine("<body>");
                html.Append("<h1>").Append(WebUtility.HtmlEncode(statement.OrganizationName)).AppendLine("</h1>");
                html.Append("<p>Household ").Append(WebUtility.HtmlEncode(statement.HouseholdId))
                    .Append(" for ").Append(statement.Year.ToString(CultureInfo.InvariantCulture)).AppendLine("</p>");
                for (int i = 0; i < statement.Lines.Count; i++)
                {
                    StatementLine line = statement.Lines[i];
                    string amount = line.AmountMinor.HasValue
                        ? MoneyFormat.Usd(line.AmountMinor.Value)
                        : WebUtility.HtmlEncode(line.NonCashDescription) + " (not valued)";
                    html.Append("<p>").Append(WebUtility.HtmlEncode(line.GiftId)).Append(' ')
                        .Append(amount).Append(" ").Append(WebUtility.HtmlEncode(line.Statement)).AppendLine("</p>");
                }

                html.AppendLine("</body>");
                html.AppendLine("</html>");
                return html.ToString();
            }

            /// <summary>Renders the year-end statement as plain text.</summary>
            /// <param name="statement">The statement to render.</param>
            /// <returns>The plain text.</returns>
            public string RenderText(YearEndStatement statement)
            {
                string amount = MoneyFormat.Usd(statement.CashTotalMinor);
                return statement.HouseholdId + " " + statement.Year.ToString(CultureInfo.InvariantCulture)
                    + " " + amount + " " + statement.OrganizationName;
            }
        }
    }
}
