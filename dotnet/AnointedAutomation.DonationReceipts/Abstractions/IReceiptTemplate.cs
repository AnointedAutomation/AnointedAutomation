// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DonationReceipts.Abstractions
{
    /// <summary>
    /// Turns one <see cref="Receipt"/> or one <see cref="YearEndStatement"/> into the HTML and plain text a donor
    /// receives. A template decides wording and layout only; the rules that decide what the acknowledgment must say
    /// live elsewhere. Receipts and statements share one template, so a donor gets one look for both documents.
    /// </summary>
    public interface IReceiptTemplate
    {
        /// <summary>Renders the acknowledgment as HTML.</summary>
        /// <param name="receipt">The acknowledgment to render.</param>
        /// <returns>The HTML document body.</returns>
        string RenderHtml(Receipt receipt);

        /// <summary>Renders the acknowledgment as plain text, for the email body.</summary>
        /// <param name="receipt">The acknowledgment to render.</param>
        /// <returns>The plain text acknowledgment.</returns>
        string RenderText(Receipt receipt);

        /// <summary>Renders a year-end statement as HTML.</summary>
        /// <param name="statement">The statement to render.</param>
        /// <returns>The HTML document.</returns>
        string RenderHtml(YearEndStatement statement);

        /// <summary>Renders a year-end statement as plain text, for the email body.</summary>
        /// <param name="statement">The statement to render.</param>
        /// <returns>The plain text statement.</returns>
        string RenderText(YearEndStatement statement);
    }
}
