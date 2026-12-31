// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;
using AnointedAutomation.DonationReceipts.Abstractions;
using AnointedAutomation.DonationReceipts.Formatting;
using AnointedAutomation.DonationReceipts.Statements;

namespace AnointedAutomation.DonationReceipts.Templates
{
    /// <summary>
    /// The stock template: it turns one <see cref="Receipt"/> or one <see cref="YearEndStatement"/> into a complete
    /// HTML document and the plain text of an email body. The header and footer come from
    /// <see cref="TemplateSections"/>; every value is HTML-encoded before it reaches the page, and the legal body and
    /// goods-or-services statement are printed as the rules decided them.
    /// </summary>
    public sealed class HtmlReceiptTemplate : IReceiptTemplate
    {
        private const string DefinitionEnd = "</dd>\n";
        private const string SectionEnd = "</section>\n";
        private const string SectionStart = "<section>\n";

        private const string Style = "<style>\n"
            + "body { font-family: Georgia, serif; margin: 2rem; }\n"
            + "header { border-bottom: 1px solid black; margin-bottom: 1rem; }\n"
            + "dt { font-weight: bold; }\n"
            + "dd { margin: 0 0 0.5rem 1rem; }\n"
            + "table { border-collapse: collapse; width: 100%; }\n"
            + "th, td { text-align: left; padding: 0.25rem 0.5rem; border-bottom: 1px solid black; }\n"
            + "footer { border-top: 1px solid black; margin-top: 1rem; padding-top: 0.5rem; }\n"
            + "@media print { body { margin: 0; } header, footer { border: 0; } }\n"
            + "</style>\n";
        private const string TableCellEnd = "</td>";

        private readonly TemplateSections _sections;

        /// <summary>Creates the stock template from caller-chosen sections and a language code.</summary>
        /// <param name="sections">The header and footer around the legal body. Not null.</param>
        /// <param name="language">A language code such as <c>en</c> or <c>en-US</c>.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">The language is not two lower-case letters with an optional region.</exception>
        public HtmlReceiptTemplate(TemplateSections sections, string language)
        {
            if (sections == null)
            {
                throw new ArgumentNullException(nameof(sections));
            }
            if (language == null)
            {
                throw new ArgumentNullException(nameof(language));
            }
            if (!ReceiptFormat.IsLanguage(language))
            {
                throw new ArgumentException("A language must be two lower-case letters, optionally followed by a hyphen and two upper-case letters.", nameof(language));
            }

            _sections = sections;
            Language = language;
        }

        /// <summary>The language code printed on the document.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Language { get; }

        /// <summary>The header and footer around the legal body.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public TemplateSections Sections { get { return _sections; } }

        /// <summary>Renders one receipt as a complete HTML document.</summary>
        /// <param name="receipt">The acknowledgment to render. Not null.</param>
        /// <returns>The HTML document, ending with a line feed.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="receipt"/> is null.</exception>
        /// <exception cref="ArgumentException">A section holds an unknown token.</exception>
        public string RenderHtml(Receipt receipt)
        {
            if (receipt == null)
            {
                throw new ArgumentNullException(nameof(receipt));
            }

            string title = "Receipt " + receipt.ReceiptNumber;
            string issuedOn = DateText(receipt.IssuedOn);
            StringBuilder html = new StringBuilder();
            html.Append("<!DOCTYPE html>\n");
            html.Append("<html lang=\"").Append(Encode(Language)).Append("\">\n");
            html.Append("<head>\n");
            html.Append("<meta charset=\"utf-8\">\n");
            html.Append("<title>").Append(Encode(title)).Append("</title>\n");
            html.Append(Style);
            html.Append("</head>\n");
            html.Append("<body>\n");
            html.Append("<header>\n");
            html.Append(Resolve(_sections.Header, receipt.OrganizationName, receipt.OrganizationEin, receipt.SignerName, receipt.SignerTitle, issuedOn));
            html.Append("</header>\n");
            html.Append(SectionStart);
            html.Append("<p>Written acknowledgment of a charitable contribution</p>\n");
            html.Append("<dl>\n");
            html.Append("<dt>Receipt number</dt><dd>").Append(Encode(receipt.ReceiptNumber)).Append(DefinitionEnd);
            html.Append("<dt>Issued on</dt><dd>").Append(Encode(issuedOn)).Append(DefinitionEnd);
            html.Append("<dt>Donor</dt><dd>").Append(Encode(receipt.DonorName)).Append(DefinitionEnd);
            html.Append("<dt>Gift date</dt><dd>").Append(Encode(DateText(receipt.GiftDate))).Append(DefinitionEnd);
            html.Append("<dt>Gift id</dt><dd>").Append(Encode(receipt.GiftId)).Append(DefinitionEnd);
            if (receipt.AmountMinor.HasValue)
            {
                html.Append("<dt>Amount</dt><dd>").Append(MoneyFormat.Usd(receipt.AmountMinor.Value)).Append(DefinitionEnd);
            }
            else
            {
                html.Append("<dt>Non-cash gift</dt><dd>").Append(Encode(receipt.NonCashDescription)).Append(DefinitionEnd);
            }

            html.Append("<dt>Acknowledgment</dt><dd>").Append(Encode(receipt.Acknowledgment.ToString())).Append(DefinitionEnd);
            html.Append("</dl>\n");
            html.Append(SectionEnd);
            html.Append(SectionStart);
            html.Append("<h2>Goods or services</h2>\n");
            html.Append("<p>").Append(Encode(receipt.Statement)).Append("</p>\n");
            html.Append(SectionEnd);
            if (receipt.QuidProQuoResult != null)
            {
                html.Append(SectionStart);
                html.Append("<h2>Quid pro quo disclosure</h2>\n");
                html.Append("<p>Deductible amount: ").Append(MoneyFormat.Usd(receipt.QuidProQuoResult.DeductibleMinor)).Append("</p>\n");
                html.Append(SectionEnd);
            }

            html.Append("<footer>\n");
            html.Append(Resolve(_sections.Footer, receipt.OrganizationName, receipt.OrganizationEin, receipt.SignerName, receipt.SignerTitle, issuedOn));
            html.Append("</footer>\n");
            html.Append("</body>\n");
            html.Append("</html>\n");
            return html.ToString();
        }

        /// <summary>Renders one year-end statement as a complete HTML document.</summary>
        /// <param name="statement">The statement to render. Not null.</param>
        /// <returns>The HTML document, ending with a line feed.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="statement"/> is null.</exception>
        /// <exception cref="ArgumentException">A section holds an unknown token.</exception>
        public string RenderHtml(YearEndStatement statement)
        {
            if (statement == null)
            {
                throw new ArgumentNullException(nameof(statement));
            }

            string title = "Year-end giving statement " + YearText(statement.Year);
            string issuedOn = DateText(statement.IssuedOn);
            StringBuilder html = new StringBuilder();
            html.Append("<!DOCTYPE html>\n");
            html.Append("<html lang=\"").Append(Encode(Language)).Append("\">\n");
            html.Append("<head>\n");
            html.Append("<meta charset=\"utf-8\">\n");
            html.Append("<title>").Append(Encode(title)).Append("</title>\n");
            html.Append(Style);
            html.Append("</head>\n");
            html.Append("<body>\n");
            html.Append("<header>\n");
            html.Append(Resolve(_sections.Header, statement.OrganizationName, statement.OrganizationEin, statement.SignerName, statement.SignerTitle, issuedOn));
            html.Append("</header>\n");
            html.Append(SectionStart);
            html.Append("<p>Year-end giving statement for ").Append(Encode(YearText(statement.Year))).Append("</p>\n");
            html.Append("<dl>\n");
            html.Append("<dt>Household</dt><dd>").Append(Encode(statement.HouseholdId)).Append(DefinitionEnd);
            html.Append("<dt>Issued on</dt><dd>").Append(Encode(issuedOn)).Append(DefinitionEnd);
            html.Append("<dt>Cash total</dt><dd>").Append(MoneyFormat.Usd(statement.CashTotalMinor)).Append(DefinitionEnd);
            html.Append("<dt>Non-cash gifts</dt><dd>").Append(statement.NonCashCount.ToString(CultureInfo.InvariantCulture)).Append(DefinitionEnd);
            html.Append("</dl>\n");
            html.Append(SectionEnd);
            html.Append(SectionStart);
            html.Append("<h2>Gifts</h2>\n");
            html.Append("<table>\n");
            html.Append("<thead>\n");
            html.Append("<tr><th>Gift date</th><th>Gift</th><th>Donor</th><th>Amount</th><th>Goods or services</th></tr>\n");
            html.Append("</thead>\n");
            html.Append("<tbody>\n");
            for (int i = 0; i < statement.Lines.Count; i++)
            {
                StatementLine line = statement.Lines[i];
                html.Append("<tr><td>").Append(Encode(DateText(line.GiftDate))).Append(TableCellEnd);
                html.Append("<td>").Append(Encode(line.GiftId)).Append(TableCellEnd);
                html.Append("<td>").Append(Encode(line.DonorId)).Append(TableCellEnd);
                if (line.AmountMinor.HasValue)
                {
                    html.Append("<td>").Append(MoneyFormat.Usd(line.AmountMinor.Value)).Append(TableCellEnd);
                }
                else
                {
                    html.Append("<td>").Append(Encode(line.NonCashDescription)).Append(" (not valued)</td>");
                }

                html.Append("<td>").Append(Encode(line.Statement)).Append("</td></tr>\n");
            }

            html.Append("</tbody>\n");
            html.Append("</table>\n");
            html.Append(SectionEnd);
            html.Append("<footer>\n");
            html.Append(Resolve(_sections.Footer, statement.OrganizationName, statement.OrganizationEin, statement.SignerName, statement.SignerTitle, issuedOn));
            html.Append("</footer>\n");
            html.Append("</body>\n");
            html.Append("</html>\n");
            return html.ToString();
        }

        /// <summary>Renders one receipt as the plain text of an email body.</summary>
        /// <param name="receipt">The acknowledgment to render. Not null.</param>
        /// <returns>The plain text, ending with a line feed.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="receipt"/> is null.</exception>
        public string RenderText(Receipt receipt)
        {
            if (receipt == null)
            {
                throw new ArgumentNullException(nameof(receipt));
            }

            StringBuilder text = new StringBuilder();
            text.Append(receipt.OrganizationName).Append('\n');
            text.Append("Written acknowledgment of a charitable contribution\n");
            text.Append('\n');
            text.Append("Receipt number: ").Append(receipt.ReceiptNumber).Append('\n');
            text.Append("Issued on: ").Append(DateText(receipt.IssuedOn)).Append('\n');
            text.Append("Donor: ").Append(receipt.DonorName).Append('\n');
            text.Append("Gift date: ").Append(DateText(receipt.GiftDate)).Append('\n');
            text.Append("Gift id: ").Append(receipt.GiftId).Append('\n');
            if (receipt.AmountMinor.HasValue)
            {
                text.Append("Amount: ").Append(MoneyFormat.Usd(receipt.AmountMinor.Value)).Append('\n');
            }
            else
            {
                text.Append("Non-cash gift: ").Append(receipt.NonCashDescription).Append('\n');
            }

            text.Append("Acknowledgment: ").Append(receipt.Acknowledgment.ToString()).Append('\n');
            text.Append('\n');
            text.Append("Goods or services: ").Append(receipt.Statement).Append('\n');
            if (receipt.QuidProQuoResult != null)
            {
                text.Append('\n');
                text.Append("Quid pro quo disclosure\n");
                text.Append("Deductible amount: ").Append(MoneyFormat.Usd(receipt.QuidProQuoResult.DeductibleMinor)).Append('\n');
            }

            text.Append('\n');
            text.Append("EIN: ").Append(receipt.OrganizationEin).Append('\n');
            return text.ToString();
        }

        /// <summary>Renders one year-end statement as the plain text of an email body.</summary>
        /// <param name="statement">The statement to render. Not null.</param>
        /// <returns>The plain text, ending with a line feed.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="statement"/> is null.</exception>
        public string RenderText(YearEndStatement statement)
        {
            if (statement == null)
            {
                throw new ArgumentNullException(nameof(statement));
            }

            StringBuilder text = new StringBuilder();
            text.Append(statement.OrganizationName).Append('\n');
            text.Append("Year-end giving statement for ").Append(YearText(statement.Year)).Append('\n');
            text.Append('\n');
            text.Append("Household: ").Append(statement.HouseholdId).Append('\n');
            text.Append("Issued on: ").Append(DateText(statement.IssuedOn)).Append('\n');
            text.Append("Cash total: ").Append(MoneyFormat.Usd(statement.CashTotalMinor)).Append('\n');
            text.Append("Non-cash gifts: ").Append(statement.NonCashCount.ToString(CultureInfo.InvariantCulture)).Append('\n');
            text.Append('\n');
            text.Append("Gifts\n");
            for (int i = 0; i < statement.Lines.Count; i++)
            {
                StatementLine line = statement.Lines[i];
                text.Append(DateText(line.GiftDate)).Append(' ').Append(line.GiftId);
                if (line.AmountMinor.HasValue)
                {
                    text.Append(' ').Append(MoneyFormat.Usd(line.AmountMinor.Value));
                }
                else
                {
                    text.Append(' ').Append(line.NonCashDescription).Append(" (not valued)");
                }

                text.Append('\n');
                text.Append("Goods or services: ").Append(line.Statement).Append('\n');
            }

            text.Append('\n');
            text.Append("EIN: ").Append(statement.OrganizationEin).Append('\n');
            return text.ToString();
        }

        /// <summary>Formats a date as <c>yyyy-MM-dd</c> without the caller's culture.</summary>
        /// <param name="date">The date.</param>
        /// <returns>The date as yyyy-MM-dd.</returns>
        private static string DateText(DateOnly date)
        {
            return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        /// <summary>Encodes text for HTML, keeping the exact bytes WebUtility produces.</summary>
        /// <param name="value">The text, or null.</param>
        /// <returns>The HTML encoded text, empty when null.</returns>
        private static string Encode(string? value)
        {
            if (value == null)
            {
                return string.Empty;
            }

            return WebUtility.HtmlEncode(value);
        }

        /// <summary>Replaces the section tokens with HTML-encoded values.</summary>
        /// <param name="fragment">The template fragment.</param>
        /// <param name="organizationName">The organization name.</param>
        /// <param name="organizationEin">The organization EIN.</param>
        /// <param name="signerName">The signer name, or null.</param>
        /// <param name="signerTitle">The signer title, or null.</param>
        /// <param name="issuedOn">The issue date text.</param>
        /// <returns>The fragment with its placeholders replaced.</returns>
        private static string Resolve(string fragment, string organizationName, string organizationEin, string? signerName, string? signerTitle, string issuedOn)
        {
            Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.Ordinal);
            values.Add("organizationName", Encode(organizationName));
            values.Add("organizationEin", Encode(organizationEin));
            values.Add("signerName", Encode(signerName));
            values.Add("signerTitle", Encode(signerTitle));
            values.Add("issuedOn", Encode(issuedOn));
            return TokenReplacer.Replace(fragment, values);
        }

        /// <summary>Formats a year without the caller's culture.</summary>
        /// <param name="year">The year.</param>
        /// <returns>The year as text.</returns>
        private static string YearText(int year)
        {
            return year.ToString(CultureInfo.InvariantCulture);
        }
    }
}
