// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DonationReceipts.Abstractions
{
    /// <summary>
    /// Turns one <see cref="Receipt"/> into the HTML and plain text a donor receives. A template decides wording and
    /// layout only; the rules that decide what the acknowledgment must say live elsewhere.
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

        /// <summary>Renders one year-end statement as HTML.</summary>
        /// <param name="statement">The statement to render.</param>
        /// <returns>The HTML document, ending with a line feed.</returns>
        /// <exception cref="NotSupportedException">The template does not render statements.</exception>
        string RenderHtml(YearEndStatement statement)
        {
            throw new NotSupportedException("This template does not render year-end statements.");
        }

        /// <summary>Renders one year-end statement as plain text, for the email body.</summary>
        /// <param name="statement">The statement to render.</param>
        /// <returns>The plain text statement.</returns>
        /// <exception cref="NotSupportedException">The template does not render statements.</exception>
        string RenderText(YearEndStatement statement)
        {
            throw new NotSupportedException("This template does not render year-end statements.");
        }
    }
}
