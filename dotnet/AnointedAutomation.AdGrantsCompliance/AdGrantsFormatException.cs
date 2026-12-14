// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;

namespace AnointedAutomation.AdGrantsCompliance
{
    /// <summary>
    /// Raised when an exported CSV cannot be read: a missing column, a blank required value, a number or date that is
    /// not valid, or a row that names a campaign or ad group the export did not include. The message names the export and
    /// the 1-based line, so a person can find the cell in the file they downloaded.
    /// </summary>
    public sealed class AdGrantsFormatException : FormatException
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="message">What is wrong. Not null or blank.</param>
        /// <param name="export">The export name, for example <c>campaigns</c>. Not null or blank.</param>
        /// <param name="line">The 1-based line in the export. At least 1.</param>
        /// <exception cref="ArgumentException">The message or export is null or blank, or the line is below 1.</exception>
        public AdGrantsFormatException(string message, string export, int line)
            : base(BuildMessage(message, export, line))
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("A format error needs a message.", nameof(message));
            }
            if (string.IsNullOrWhiteSpace(export))
            {
                throw new ArgumentException("A format error needs the export name.", nameof(export));
            }
            if (line < 1)
            {
                throw new ArgumentException("A format error line is 1-based.", nameof(line));
            }

            this.Export = export;
            this.line = line;
        }

        /// <summary>The export name, for example <c>campaigns</c>.</summary>
        public string Export { get; }

        /// <summary>The 1-based line in the export.</summary>
        public int line { get; }

        private static string BuildMessage(string message, string export, int line)
        {
            return export + ".csv line " + line.ToString(CultureInfo.InvariantCulture) + ": " + message;
        }
    }
}
