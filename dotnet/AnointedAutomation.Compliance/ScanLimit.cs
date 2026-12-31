// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Compliance
{
    /// <summary>
    /// The failure of a scan that found more files than its limit. A partial read would report Pass, Fail or
    /// NotApplicable on evidence that was never looked at, so the scan refuses instead.
    /// </summary>
    internal static class ScanLimit
    {
        /// <summary>
        /// The key that marks an exception as the file-limit failure, so the runner can show its guidance without
        /// trusting the exception type.
        /// </summary>
        internal const string LimitMarker = "AnointedAutomation.Compliance.ScanLimit";

        /// <summary>
        /// Builds and logs the error for a checkout over the file limit.
        /// </summary>
        /// <param name="context">The checkout.</param>
        /// <returns>The exception to throw.</returns>
        public static InvalidOperationException Exceeded(CollectorContext context)
        {
            string message = "The checkout has more than " + context.Options.MaxScannedFiles
                + " files to scan, so an audit would rest on partial evidence. Raise the limit with --max-files <n>, "
                + "exclude generated or vendored folders with --exclude <glob>, or point --path at a smaller directory.";
            InvalidOperationException exception = new(message);
            exception.Data[LimitMarker] = context.Options.MaxScannedFiles;
            LogMessage.Error("ScanLimit.Exceeded: the checkout '" + context.RootPath + "' " + message);
            return exception;
        }
    }
}
