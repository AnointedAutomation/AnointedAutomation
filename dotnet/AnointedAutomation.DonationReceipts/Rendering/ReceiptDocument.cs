// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text;
using AnointedAutomation.DonationReceipts.Abstractions;

namespace AnointedAutomation.DonationReceipts.Rendering
{
    /// <summary>
    /// Turns one <see cref="Receipt"/> into the document a donor keeps: the template's HTML, and, when the caller brings
    /// a renderer, the bytes that renderer produces from it. Nothing is defaulted here: a PDF needs a renderer the
    /// caller supplies, because this package has no rendering dependency.
    /// </summary>
    public static class ReceiptDocument
    {
        /// <summary>Renders the acknowledgment as HTML through the caller's template.</summary>
        /// <param name="receipt">The acknowledgment to render. Not null.</param>
        /// <param name="template">The layout that decides the wording and order. Not null.</param>
        /// <returns>The HTML document.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static string Html(Receipt receipt, IReceiptTemplate template)
        {
            if (receipt == null)
            {
                throw new ArgumentNullException(nameof(receipt));
            }
            if (template == null)
            {
                throw new ArgumentNullException(nameof(template));
            }

            return template.RenderHtml(receipt);
        }

        /// <summary>Renders the acknowledgment as HTML and hands it to the caller's renderer.</summary>
        /// <param name="receipt">The acknowledgment to render. Not null.</param>
        /// <param name="template">The layout that decides the wording and order. Not null.</param>
        /// <param name="renderer">The engine that turns HTML into document bytes, such as a PDF library. Not null.</param>
        /// <param name="options">Title and other document settings. Not null.</param>
        /// <returns>The document bytes the renderer produced.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static byte[] Render(Receipt receipt, IReceiptTemplate template, IReceiptRenderer renderer, RenderOptions options)
        {
            if (receipt == null)
            {
                throw new ArgumentNullException(nameof(receipt));
            }
            if (template == null)
            {
                throw new ArgumentNullException(nameof(template));
            }
            if (renderer == null)
            {
                throw new ArgumentNullException(nameof(renderer));
            }
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            string html = template.RenderHtml(receipt);
            return renderer.Render(html, options);
        }

        /// <summary>Renders the plain-text acknowledgment through the caller's template.</summary>
        /// <param name="receipt">The acknowledgment to render. Not null.</param>
        /// <param name="template">The layout that decides the wording and order. Not null.</param>
        /// <returns>The plain text, ready for an email body.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static string Text(Receipt receipt, IReceiptTemplate template)
        {
            if (receipt == null)
            {
                throw new ArgumentNullException(nameof(receipt));
            }
            if (template == null)
            {
                throw new ArgumentNullException(nameof(template));
            }

            return template.RenderText(receipt);
        }

        /// <summary>Returns the HTML as UTF-8 bytes, for a caller that stores the file without a renderer.</summary>
        /// <param name="html">The HTML to encode. Not null.</param>
        /// <returns>The UTF-8 bytes.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="html"/> is null.</exception>
        public static byte[] Utf8(string html)
        {
            if (html == null)
            {
                throw new ArgumentNullException(nameof(html));
            }

            return Encoding.UTF8.GetBytes(html);
        }
    }
}
