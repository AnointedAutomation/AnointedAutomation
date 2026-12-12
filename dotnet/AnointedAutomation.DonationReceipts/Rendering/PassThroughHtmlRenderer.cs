// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text;
using AnointedAutomation.DonationReceipts.Abstractions;

namespace AnointedAutomation.DonationReceipts.Rendering
{
    /// <summary>
    /// The reference <see cref="IReceiptRenderer"/>: it returns the HTML as UTF-8 bytes with no byte order mark and
    /// adds nothing, so a caller that stores or emails HTML needs no engine and no dependency. A caller that needs a
    /// PDF implements <see cref="IReceiptRenderer"/> over its own engine instead.
    /// </summary>
    public sealed class PassThroughHtmlRenderer : IReceiptRenderer
    {
        /// <summary>Returns the HTML as UTF-8 bytes, unchanged.</summary>
        /// <param name="html">The HTML to encode. Not null.</param>
        /// <param name="options">Title and other document settings. Not null.</param>
        /// <returns>The UTF-8 bytes of the HTML, without a byte order mark.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public byte[] Render(string html, RenderOptions options)
        {
            if (html == null)
            {
                throw new ArgumentNullException(nameof(html));
            }
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            return Encoding.UTF8.GetBytes(html);
        }
    }
}
