// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;
using System.Net;
using System.Text;
using AnointedAutomation.DonationReceipts.Abstractions;
using AnointedAutomation.DonationReceipts.Formatting;
using AnointedAutomation.DonationReceipts.Rules;

namespace AnointedAutomation.DonationReceipts.Templates
{
    /// <summary>
    /// The stock acknowledgment layout: a self-contained HTML document and a plain-text body that print the same data
    /// in the same order, so an email and its attachment never disagree. Every value is HTML-escaped, and the layout
    /// reads no clock, no culture and no random value, so the same receipt always renders the same bytes. A caller that
    /// needs its own wording passes another <see cref="IReceiptTemplate"/>.
    /// </summary>
    public sealed class HtmlReceiptTemplate : IReceiptTemplate
    {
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
            html.Append("<html lang=\"en\">\n");
            html.Append("<head>\n");
            html.Append("<meta charset=\"utf-8\">\n");
            html.Append("<title>Receipt ").Append(Escape(receipt.ReceiptNumber)).Append("</title>\n");
            html.Append("</head>\n");
            html.Append("<body>\n");
            html.Append("<h1>").Append(Escape(receipt.OrganizationName)).Append("</h1>\n");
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
            html.Append("<h2>Goods or services</h2>\n");
            html.Append("<p>").Append(Escape(receipt.Statement)).Append("</p>\n");
            QuidProQuoResult? quidProQuo = receipt.QuidProQuoResult;
            if (quidProQuo != null)
            {
                html.Append("<h2>Quid pro quo disclosure</h2>\n");
                html.Append("<p>").Append(Escape(quidProQuo.Disclosure)).Append("</p>\n");
                html.Append("<p>Deductible amount: ").Append(Escape(quidProQuo.DeductibleText())).Append("</p>\n");
            }
            html.Append("<footer>\n");
            html.Append("<p>EIN ").Append(Escape(receipt.OrganizationEin)).Append("</p>\n");
            html.Append("</footer>\n");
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
