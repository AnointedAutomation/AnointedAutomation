// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DonationReceipts.Abstractions
{
    /// <summary>
    /// Turns rendered HTML into a document a donor can keep, such as a PDF. Implementations bring their own engine;
    /// this package has no rendering dependency.
    /// </summary>
    public interface IReceiptRenderer
    {
        /// <summary>Renders HTML into a document.</summary>
        /// <param name="html">The HTML to render.</param>
        /// <param name="options">Title and other document settings.</param>
        /// <returns>The document bytes.</returns>
        byte[] Render(string html, RenderOptions options);
    }
}
