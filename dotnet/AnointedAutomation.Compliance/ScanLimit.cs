// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Optimization.Logging;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The failure of a scan that found more files than its limit. A partial read would report Pass, Fail or
    /// NotApplicable on evidence that was never looked at, so the scan refuses instead.
    /// </summary>
    internal static class ScanLimit
    {
        /// <summary>
        /// Builds and logs the error for a checkout over the file limit.
        /// </summary>
        /// <param name="context">The checkout.</param>
        /// <returns>The exception to throw.</returns>
        public static InvalidOperationException Exceeded(CollectorContext context)
        {
            string message = "The checkout '" + context.RootPath + "' has more than " + context.Options.MaxScannedFiles
                + " files to scan, so an audit would rest on partial evidence. Raise the limit with --max-files <n>, "
                + "exclude generated or vendored folders with --exclude <glob>, or point --path at a smaller directory.";
            LogMessage.Error("ScanLimit.Exceeded: " + message);
            return new InvalidOperationException(message);
        }
    }
}
