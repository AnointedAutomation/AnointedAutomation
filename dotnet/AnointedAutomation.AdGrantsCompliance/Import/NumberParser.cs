// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;

namespace AnointedAutomation.AdGrantsCompliance.Import
{
    /// <summary>
    /// Reads the numbers of a Google Ads export as the export writes them: a thousands comma is removed, a trailing
    /// percent sign divides by 100, and <c>--</c> or an empty cell is null, never zero.
    /// </summary>
    internal static class NumberParser
    {
        /// <summary>Reads a decimal number, which may carry a thousands comma or a trailing percent sign.</summary>
        /// <param name="cell">The cell text. Not null.</param>
        /// <param name="report">The report the cell is in, for the error message.</param>
        /// <param name="column">The canonical column name, for the error message.</param>
        /// <param name="row">The 1-based file line, for the error message.</param>
        /// <returns>The number, or null when the cell is <c>--</c> or empty.</returns>
        /// <exception cref="AdGrantsCsvException">The cell is not a number.</exception>
        internal static decimal? ParseDecimal(string cell, ReportType report, string column, int row)
        {
            string text = Normalize(cell);
            if (text.Length == 0)
            {
                return null;
            }

            bool percent = false;
            if (text.EndsWith("%", StringComparison.Ordinal))
            {
                percent = true;
                text = text.Substring(0, text.Length - 1).Trim();
            }

            decimal value;
            if (!decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out value))
            {
                throw new AdGrantsCsvException(
                    report,
                    column,
                    row,
                    "The value '" + cell + "' is not a number.");
            }

            if (percent)
            {
                return value / 100m;
            }

            return value;
        }

        /// <summary>Reads a whole number, which may carry a thousands comma.</summary>
        /// <param name="cell">The cell text. Not null.</param>
        /// <param name="report">The report the cell is in, for the error message.</param>
        /// <param name="column">The canonical column name, for the error message.</param>
        /// <param name="row">The 1-based file line, for the error message.</param>
        /// <returns>The number, or null when the cell is <c>--</c> or empty.</returns>
        /// <exception cref="AdGrantsCsvException">The cell is not a whole number.</exception>
        internal static long? ParseCount(string cell, ReportType report, string column, int row)
        {
            decimal? value = ParseDecimal(cell, report, column, row);
            if (!value.HasValue)
            {
                return null;
            }

            decimal number = value.Value;
            if (number != decimal.Truncate(number))
            {
                throw new AdGrantsCsvException(
                    report,
                    column,
                    row,
                    "The value '" + cell + "' is not a whole number.");
            }
            if (number < long.MinValue || number > long.MaxValue)
            {
                throw new AdGrantsCsvException(
                    report,
                    column,
                    row,
                    "The value '" + cell + "' is too large.");
            }

            return (long)number;
        }

        /// <summary>Reads a Quality Score, which is 1 to 10.</summary>
        /// <param name="cell">The cell text. Not null.</param>
        /// <param name="report">The report the cell is in, for the error message.</param>
        /// <param name="column">The canonical column name, for the error message.</param>
        /// <param name="row">The 1-based file line, for the error message.</param>
        /// <returns>The score from 1 to 10, or null when the cell is <c>--</c> or empty.</returns>
        /// <exception cref="AdGrantsCsvException">The cell is not a whole number from 1 to 10.</exception>
        internal static int? ParseQualityScore(string cell, ReportType report, string column, int row)
        {
            long? value = ParseCount(cell, report, column, row);
            if (!value.HasValue)
            {
                return null;
            }
            if (value.Value < 1 || value.Value > 10)
            {
                throw new AdGrantsCsvException(
                    report,
                    column,
                    row,
                    "The Quality Score '" + cell + "' is not from 1 to 10.");
            }

            return (int)value.Value;
        }

        /// <summary>Removes the trim and the commas, and turns the no-data marks into an empty text.</summary>
        /// <param name="cell">The cell text. Not null.</param>
        /// <returns>The text to parse, empty when the export has no data.</returns>
        private static string Normalize(string cell)
        {
            string text = cell.Trim().Replace(",", string.Empty);
            if (string.Equals(text, "--", StringComparison.Ordinal)
                || string.Equals(text, "\u2014", StringComparison.Ordinal))
            {
                return string.Empty;
            }

            return text;
        }
    }
}
