// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using AnointedAutomation.DonationReceipts.Abstractions;
using AnointedAutomation.DonationReceipts.Formatting;
using AnointedAutomation.DonationReceipts.Rules;

namespace AnointedAutomation.DonationReceipts.Templates
{
    /// <summary>
    /// The stock layout for receipts and year-end statements: a self-contained HTML document and a plain-text body
    /// that print the same data in the same order, so an email and its attachment never disagree. Every value is
    /// HTML-encoded, the document points at no script, stylesheet, font or image, and the layout reads no clock, no
    /// culture and no random value, so the same document always renders the same bytes. The header and footer are
    /// <see cref="TemplateSections"/> the caller passes explicitly; the body and the goods-or-services statement are
    /// fixed, because they carry the legal text.
    /// </summary>
    /// <remarks>
    /// <see cref="TemplateSections"/> is an HTML fragment, so it changes the HTML document only; the plain-text form
    /// prints the same fields with fixed labels. A token whose value a receipt or statement does not carry, which is
    /// the case for <c>{signerName}</c> and <c>{signerTitle}</c>, renders as an empty string inside that token and
    /// nothing else changes.
    /// </remarks>
    public sealed class HtmlReceiptTemplate : IReceiptTemplate
    {
        /// <summary>The languages an HTML document may declare: a lower-case code, optionally with a region.</summary>
        private static readonly Regex LanguagePattern = new Regex("^[a-z]{2}(-[A-Z]{2})?$", RegexOptions.CultureInvariant);

        /// <summary>The one print stylesheet, so the document needs no external file.</summary>
        private const string StyleBlock =
            "body { font-family: Georgia, serif; margin: 2rem; }\n"
            + "header { border-bottom: 1px solid black; margin-bottom: 1rem; }\n"
            + "dt { font-weight: bold; }\n"
            + "dd { margin: 0 0 0.5rem 1rem; }\n"
            + "table { border-collapse: collapse; width: 100%; }\n"
            + "th, td { text-align: left; padding: 0.25rem 0.5rem; border-bottom: 1px solid black; }\n"
            + "footer { border-top: 1px solid black; margin-top: 1rem; padding-top: 0.5rem; }\n"
            + "@media print { body { margin: 0; } header, footer { border: 0; } }\n";

        /// <summary>Creates the stock template.</summary>
        /// <param name="sections">The header and footer the caller chose, usually <see cref="TemplateSections.Default"/>. Not null.</param>
        /// <param name="language">The document language, such as <c>en</c> or <c>en-US</c>. Not null or empty.</param>
        /// <exception cref="ArgumentNullException"><paramref name="sections"/> is null.</exception>
        /// <exception cref="ArgumentException">
        /// <paramref name="language"/> is empty or is not a language code such as <c>en</c> or <c>en-US</c>.
        /// </exception>
        public HtmlReceiptTemplate(TemplateSections sections, string language)
        {
            if (sections == null)
            {
                throw new ArgumentNullException(nameof(sections));
            }
            if (string.IsNullOrWhiteSpace(language))
            {
                throw new ArgumentException("A template needs a language code such as en or en-US.", nameof(language));
            }
            if (!LanguagePattern.IsMatch(language))
            {
                throw new ArgumentException("Language " + language + " is not a code such as en or en-US.", nameof(language));
            }

            Sections = sections;
            Language = language;
        }

        /// <summary>The header and footer the caller chose.</summary>
        public TemplateSections Sections { get; }

        /// <summary>The document language, such as <c>en</c>.</summary>
        public string Language { get; }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="receipt"/> is null.</exception>
        public string RenderHtml(Receipt receipt)
        {
            if (receipt == null)
            {
                throw new ArgumentNullException(nameof(receipt));
            }

            StringBuilder html = new StringBuilder();
            html.Append("<!DOCTYPE html>\n");
            html.Append("<html lang=\"").Append(Language).Append("\">\n");
            html.Append("<head>\n");
            html.Append("<meta charset=\"utf-8\">\n");
            html.Append("<title>Receipt ").Append(Escape(receipt.ReceiptNumber)).Append("</title>\n");
            html.Append("<style>\n").Append(StyleBlock).Append("</style>\n");
            html.Append("</head>\n");
            html.Append("<body>\n");
            AppendHeader(html, receipt.OrganizationName, receipt.OrganizationEin, receipt.IssuedOn);
            AppendBody(html, receipt);
            AppendStatement(html, receipt);
            AppendFooter(html, receipt.OrganizationName, receipt.OrganizationEin, receipt.IssuedOn);
            html.Append("</body>\n");
            html.Append("</html>\n");
            return html.ToString();
        }

        /// <inheritdoc />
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
            AppendLine(text, "Receipt number", receipt.ReceiptNumber);
            AppendLine(text, "Issued on", DateText(receipt.IssuedOn));
            AppendLine(text, "Donor", receipt.DonorName);
            AppendLine(text, "Gift date", DateText(receipt.GiftDate));
            AppendLine(text, "Gift id", receipt.GiftId);
            AppendAmountLine(text, receipt);
            AppendLine(text, "Acknowledgment", receipt.Acknowledgment.ToString());
            text.Append('\n');
            AppendLine(text, "Goods or services", receipt.Statement);
            QuidProQuoResult? quidProQuo = receipt.QuidProQuoResult;
            if (quidProQuo != null)
            {
                text.Append('\n');
                AppendLine(text, "Quid pro quo", quidProQuo.Disclosure);
                AppendLine(text, "Deductible amount", quidProQuo.DeductibleText());
            }
            text.Append('\n');
            AppendLine(text, "EIN", receipt.OrganizationEin);
            return text.ToString();
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="statement"/> is null.</exception>
        public string RenderHtml(YearEndStatement statement)
        {
            if (statement == null)
            {
                throw new ArgumentNullException(nameof(statement));
            }

            StringBuilder html = new StringBuilder();
            html.Append("<!DOCTYPE html>\n");
            html.Append("<html lang=\"").Append(Language).Append("\">\n");
            html.Append("<head>\n");
            html.Append("<meta charset=\"utf-8\">\n");
            html.Append("<title>Year-end statement ").Append(statement.Year.ToString(CultureInfo.InvariantCulture)).Append(" for ").Append(Escape(statement.DonorName)).Append("</title>\n");
            html.Append("<style>\n").Append(StyleBlock).Append("</style>\n");
            html.Append("</head>\n");
            html.Append("<body>\n");
            AppendHeader(html, statement.OrganizationName, statement.OrganizationEin, null);
            html.Append("<section>\n");
            html.Append("<p>Year-end giving statement for ").Append(statement.Year.ToString(CultureInfo.InvariantCulture)).Append("</p>\n");
            html.Append("<dl>\n");
            AppendRow(html, "Donor", statement.DonorName);
            AppendRow(html, "Year", statement.Year.ToString(CultureInfo.InvariantCulture));
            AppendRow(html, "Cash total", MoneyFormat.Usd(statement.TotalCashMinor));
            AppendRow(html, "Non-cash gifts", statement.NonCashGiftCount.ToString(CultureInfo.InvariantCulture));
            html.Append("</dl>\n");
            html.Append("</section>\n");
            html.Append("<section>\n");
            html.Append("<h2>Gifts</h2>\n");
            html.Append("<table>\n");
            html.Append("<thead>\n");
            html.Append("<tr><th>Date</th><th>Receipt</th><th>Amount or property</th><th>Goods or services</th></tr>\n");
            html.Append("</thead>\n");
            html.Append("<tbody>\n");
            for (int i = 0; i < statement.Lines.Count; i++)
            {
                YearEndLine line = statement.Lines[i];
                html.Append("<tr>");
                html.Append("<td>").Append(DateText(line.GiftDate)).Append("</td>");
                html.Append("<td>").Append(Escape(line.ReceiptNumber)).Append("</td>");
                html.Append("<td>").Append(Escape(AmountText(line))).Append("</td>");
                html.Append("<td>").Append(Escape(line.Statement)).Append("</td>");
                html.Append("</tr>\n");
            }
            html.Append("</tbody>\n");
            html.Append("</table>\n");
            html.Append("<p>").Append(Escape(statement.Statement)).Append("</p>\n");
            html.Append("</section>\n");
            AppendFooter(html, statement.OrganizationName, statement.OrganizationEin, null);
            html.Append("</body>\n");
            html.Append("</html>\n");
            return html.ToString();
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException"><paramref name="statement"/> is null.</exception>
        public string RenderText(YearEndStatement statement)
        {
            if (statement == null)
            {
                throw new ArgumentNullException(nameof(statement));
            }

            StringBuilder text = new StringBuilder();
            text.Append(statement.OrganizationName).Append('\n');
            text.Append("Year-end giving statement for ").Append(statement.Year.ToString(CultureInfo.InvariantCulture)).Append('\n');
            text.Append('\n');
            AppendLine(text, "Donor", statement.DonorName);
            AppendLine(text, "Year", statement.Year.ToString(CultureInfo.InvariantCulture));
            AppendLine(text, "Cash total", MoneyFormat.Usd(statement.TotalCashMinor));
            AppendLine(text, "Non-cash gifts", statement.NonCashGiftCount.ToString(CultureInfo.InvariantCulture));
            text.Append('\n');
            text.Append("Gifts\n");
            for (int i = 0; i < statement.Lines.Count; i++)
            {
                YearEndLine line = statement.Lines[i];
                text.Append(DateText(line.GiftDate)).Append(' ').Append(line.ReceiptNumber).Append(' ').Append(AmountText(line)).Append('\n');
                AppendLine(text, "Goods or services", line.Statement);
            }
            text.Append('\n');
            AppendLine(text, "Summary", statement.Statement);
            AppendLine(text, "EIN", statement.OrganizationEin);
            return text.ToString();
        }

        /// <summary>Appends the caller's header, with every token value already HTML-encoded.</summary>
        private void AppendHeader(StringBuilder html, string organizationName, string organizationEin, DateOnly? issuedOn)
        {
            html.Append("<header>\n");
            html.Append(TokenReplacer.Replace(Sections.Header, TokenValues(organizationName, organizationEin, issuedOn)));
            html.Append("</header>\n");
        }

        /// <summary>Appends the caller's footer, with every token value already HTML-encoded.</summary>
        private void AppendFooter(StringBuilder html, string organizationName, string organizationEin, DateOnly? issuedOn)
        {
            html.Append("<footer>\n");
            html.Append(TokenReplacer.Replace(Sections.Footer, TokenValues(organizationName, organizationEin, issuedOn)));
            html.Append("</footer>\n");
        }

        /// <summary>Appends the fixed body of a receipt: the title, the fields and the amount.</summary>
        private static void AppendBody(StringBuilder html, Receipt receipt)
        {
            html.Append("<section>\n");
            html.Append("<p>Written acknowledgment of a charitable contribution</p>\n");
            html.Append("<dl>\n");
            AppendRow(html, "Receipt number", receipt.ReceiptNumber);
            AppendRow(html, "Issued on", DateText(receipt.IssuedOn));
            AppendRow(html, "Donor", receipt.DonorName);
            AppendRow(html, "Gift date", DateText(receipt.GiftDate));
            AppendRow(html, "Gift id", receipt.GiftId);
            AppendAmountRow(html, receipt);
            AppendRow(html, "Acknowledgment", receipt.Acknowledgment.ToString());
            html.Append("</dl>\n");
            html.Append("</section>\n");
        }

        /// <summary>Appends the goods-or-services statement and, when the rules produced one, the quid pro quo split.</summary>
        private static void AppendStatement(StringBuilder html, Receipt receipt)
        {
            html.Append("<section>\n");
            html.Append("<h2>Goods or services</h2>\n");
            html.Append("<p>").Append(Escape(receipt.Statement)).Append("</p>\n");
            QuidProQuoResult? quidProQuo = receipt.QuidProQuoResult;
            if (quidProQuo != null)
            {
                html.Append("<h2>Quid pro quo disclosure</h2>\n");
                html.Append("<p>").Append(Escape(quidProQuo.Disclosure)).Append("</p>\n");
                html.Append("<p>Deductible amount: ").Append(Escape(quidProQuo.DeductibleText())).Append("</p>\n");
            }
            html.Append("</section>\n");
        }

        /// <summary>Appends one HTML row, escaping name and value.</summary>
        private static void AppendRow(StringBuilder html, string name, string value)
        {
            html.Append("<dt>").Append(Escape(name)).Append("</dt><dd>").Append(Escape(value)).Append("</dd>\n");
        }

        /// <summary>Appends the amount row: cash prints its dollars, a non-cash gift prints its description.</summary>
        private static void AppendAmountRow(StringBuilder html, Receipt receipt)
        {
            long? amountMinor = receipt.AmountMinor;
            if (amountMinor.HasValue)
            {
                AppendRow(html, "Amount", MoneyFormat.Usd(amountMinor.Value));
                return;
            }

            string? nonCashDescription = receipt.NonCashDescription;
            if (nonCashDescription != null)
            {
                AppendRow(html, "Property", nonCashDescription);
                return;
            }

            // A receipt always carries an amount or a property description, so this row can never be reached with a
            // real receipt; printing neither would silently drop the gift, so the missing value is named instead.
            AppendRow(html, "Amount", "Not stated on this receipt");
        }

        /// <summary>Appends one plain-text line.</summary>
        private static void AppendLine(StringBuilder text, string name, string value)
        {
            text.Append(name).Append(": ").Append(value).Append('\n');
        }

        /// <summary>Appends the plain-text amount line, matching the HTML row.</summary>
        private static void AppendAmountLine(StringBuilder text, Receipt receipt)
        {
            long? amountMinor = receipt.AmountMinor;
            if (amountMinor.HasValue)
            {
                AppendLine(text, "Amount", MoneyFormat.Usd(amountMinor.Value));
                return;
            }

            string? nonCashDescription = receipt.NonCashDescription;
            if (nonCashDescription != null)
            {
                AppendLine(text, "Property", nonCashDescription);
                return;
            }

            AppendLine(text, "Amount", "Not stated on this receipt");
        }

        /// <summary>The amount or property text of one statement line, never a value for a non-cash gift.</summary>
        private static string AmountText(YearEndLine line)
        {
            long? amountMinor = line.AmountMinor;
            if (amountMinor.HasValue)
            {
                return MoneyFormat.Usd(amountMinor.Value);
            }

            string? nonCashDescription = line.NonCashDescription;
            if (nonCashDescription != null)
            {
                return nonCashDescription;
            }

            return "Not stated on this receipt";
        }

        /// <summary>The token values of a document, HTML-encoded before they reach the caller's section.</summary>
        private static Dictionary<string, string> TokenValues(string organizationName, string organizationEin, DateOnly? issuedOn)
        {
            Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.Ordinal);
            values.Add("organizationName", Escape(organizationName));
            values.Add("organizationEin", Escape(organizationEin));

            // A receipt and a statement carry no signer on the receipt itself, so these two tokens are empty here; a
            // caller that wants a signature adds it in TemplateSections.Footer. A token whose value the document does
            // not carry is an empty string inside that token, and nothing else changes.
            values.Add("signerName", string.Empty);
            values.Add("signerTitle", string.Empty);
            values.Add("issuedOn", issuedOn.HasValue ? DateText(issuedOn.Value) : string.Empty);
            return values;
        }

        /// <summary>Escapes a value for HTML; a null value becomes empty text.</summary>
        private static string Escape(string? value)
        {
            if (value == null)
            {
                return string.Empty;
            }

            return WebUtility.HtmlEncode(value);
        }

        /// <summary>Formats a date as <c>yyyy-MM-dd</c> without the caller's culture.</summary>
        private static string DateText(DateOnly date)
        {
            return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
    }
}
