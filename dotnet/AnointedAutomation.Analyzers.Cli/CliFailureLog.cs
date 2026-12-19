// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// Writes caught CLI failures to standard error.
    /// </summary>
    internal static class CliFailureLog
    {
        /// <summary>
        /// Formats the failure message and the caught exception for standard error.
        /// </summary>
        /// <param name="message">The message that names the operation and the affected path or project.</param>
        /// <param name="ex">The caught exception.</param>
        /// <returns>The message and the exception text.</returns>
        public static string LogFailureMessage(string message, Exception ex)
        {
            return message + Environment.NewLine + ex;
        }
    }
}
