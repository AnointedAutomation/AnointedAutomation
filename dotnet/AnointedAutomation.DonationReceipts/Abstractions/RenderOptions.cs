// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DonationReceipts.Abstractions
{
    /// <summary>
    /// Settings for <see cref="IReceiptRenderer"/>: the title the produced document carries.
    /// </summary>
    public sealed class RenderOptions
    {
        /// <summary>Creates render options.</summary>
        /// <param name="documentTitle">The title the produced document carries.</param>
        public RenderOptions(string documentTitle)
        {
            DocumentTitle = documentTitle;
        }

        /// <summary>The title the produced document carries.</summary>
        public string DocumentTitle { get; }
    }
}
