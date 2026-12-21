// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;

namespace AnointedAutomation.AdGrantsCompliance.Import
{
    /// <summary>
    /// Raised when a Google Ads CSV export cannot be read: a missing required column, a number, status or month that is
    /// not valid, a quote that is never closed, or a report that holds no header row. The message names the report, the
    /// column and the 1-based file line, so a person can find the cell in the file they downloaded.
    /// </summary>
    public sealed class AdGrantsCsvException : FormatException
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="report">The report the error is in, or <see cref="ReportType.None"/> when no report is known yet.</param>
        /// <param name="column">The canonical column name, or empty when the error is not about one column. Not null.</param>
        /// <param name="row">The 1-based file line. At least 1.</param>
        /// <param name="message">What is wrong. Not null or blank.</param>
        /// <exception cref="ArgumentException">The column is null, the row is below 1, or the message is null or blank.</exception>
        public AdGrantsCsvException(ReportType report, string column, int row, string message)
            : base(BuildMessage(report, column, row, message))
        {
            if (column == null)
            {
                throw new ArgumentException("A CSV error names the column, or uses an empty name.", nameof(column));
            }
            if (row < 1)
            {
                throw new ArgumentException("A CSV error row is 1-based.", nameof(row));
            }
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("A CSV error needs a message.", nameof(message));
            }

            this.Report = report;
            this.Column = column;
            this.Row = row;
        }

        /// <summary>The canonical column name, or empty when the error is not about one column.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2999)]
        public string Column { get; }

        /// <summary>The report the error is in, or <see cref="ReportType.None"/> when no report is known yet.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-3000)]
        public ReportType Report { get; }

        /// <summary>The 1-based file line the error is on.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(-2998)]
        public int Row { get; }

        /// <summary>Builds the message.</summary>
        /// <param name="report">The report the error is in.</param>
        /// <param name="column">The canonical column name, or empty.</param>
        /// <param name="row">The 1-based file line.</param>
        /// <param name="message">What is wrong.</param>
        /// <returns>The message that names the report, the column and the row.</returns>
        private static string BuildMessage(ReportType report, string column, int row, string message)
        {
            return report.ToString() + " report, column '" + column + "', row "
                + row.ToString(CultureInfo.InvariantCulture) + ": " + message;
        }
    }
}
