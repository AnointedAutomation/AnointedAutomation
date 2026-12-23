// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// Formats the failure text of the tool. The tool has no logger dependency, so every caught failure is formatted
    /// here with its message and exception and then written to standard error.
    /// </summary>
    internal static class CliLog
    {
        /// <summary>
        /// Formats the failure message and the caught exception as one log line.
        /// </summary>
        /// <param name="message">The failure message that names the project or file.</param>
        /// <param name="ex">The exception the failure threw.</param>
        /// <returns>The message, a new line and the exception text.</returns>
        public static string FormatLogFailure(string message, Exception ex)
        {
            return message + Environment.NewLine + ex;
        }
    }
}
