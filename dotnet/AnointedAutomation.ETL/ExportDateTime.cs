// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;
using System.Linq;

namespace AnointedAutomation.ETL
{
    /// <summary>Parsing of export dates with explicit time zone handling.</summary>
    public static class ExportDateTime
    {
        private const string ColumnLabelPrefix = "Column '";
        /// <summary>Resolves a time zone id, such as <c>UTC</c> or <c>America/New_York</c>.</summary>
        /// <param name="timeZoneId">The time zone id. Not null or blank.</param>
        /// <returns>The resolved time zone.</returns>
        /// <exception cref="ArgumentException"><paramref name="timeZoneId"/> is null or blank, or is not a known time zone.</exception>
        public static TimeZoneInfo ResolveTimeZone(string timeZoneId)
        {
            if (string.IsNullOrWhiteSpace(timeZoneId))
            {
                throw new ArgumentException("The time zone id must not be null or blank.", nameof(timeZoneId));
            }

            if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out TimeZoneInfo? matched) || matched == null)
            {
                throw new ArgumentException("Unknown time zone '" + timeZoneId + "'.", nameof(timeZoneId));
            }

            return matched;
        }

        /// <summary>Parses an export date cell. A value that carries its own offset is used as is; otherwise the value is read as wall time in the column's time zone.</summary>
        /// <param name="column">The column the value came from.</param>
        /// <param name="text">The date text. Not null.</param>
        /// <returns>The parsed date with its explicit time zone.</returns>
        /// <exception cref="ArgumentException">The column's time zone is unknown.</exception>
        /// <exception cref="ExportColumnException">The text is not a date.</exception>
        public static DateTimeOffset Parse(ExportColumn column, string text)
        {
            if (column == null)
            {
                throw new ArgumentNullException(nameof(column));
            }

            if (string.IsNullOrWhiteSpace(column.TimeZone))
            {
                throw new ArgumentException("A Date column must declare a time zone.", nameof(column));
            }

            return Parse(column, text, 0, ResolveTimeZone(column.TimeZone));
        }

        /// <summary>Parses an export date cell and reports the row when the value is invalid.</summary>
        /// <param name="column">The column the value came from.</param>
        /// <param name="text">The date text. Not null.</param>
        /// <param name="row">The logical row number in the source file.</param>
        /// <returns>The parsed date with its explicit time zone.</returns>
        /// <exception cref="ArgumentException">The column's time zone is unknown.</exception>
        /// <exception cref="ExportColumnException">The text is not a date or falls in a DST gap or overlap.</exception>
        public static DateTimeOffset Parse(ExportColumn column, string text, int row)
        {
            if (column == null)
            {
                throw new ArgumentNullException(nameof(column));
            }

            if (string.IsNullOrWhiteSpace(column.TimeZone))
            {
                throw new ArgumentException("A Date column must declare a time zone.", nameof(column));
            }

            return Parse(column, text, row, ResolveTimeZone(column.TimeZone));
        }

        /// <summary>Parses an export date cell with a time zone already resolved once per column.</summary>
        /// <param name="column">The column the value came from.</param>
        /// <param name="text">The date text. Not null.</param>
        /// <param name="row">The logical row number in the source file.</param>
        /// <param name="timeZone">The column's time zone, resolved once per column.</param>
        /// <returns>The parsed date with its explicit time zone.</returns>
        /// <exception cref="ExportColumnException">The text is not a date or falls in a DST gap or overlap.</exception>
        public static DateTimeOffset Parse(ExportColumn column, string text, int row, TimeZoneInfo timeZone)
        {
            if (column == null)
            {
                throw new ArgumentNullException(nameof(column));
            }

            if (timeZone == null)
            {
                throw new ArgumentNullException(nameof(timeZone));
            }

             string? format = column.Format;
             if (format != null)
             {
                 return ParseFormatted(column, text, row, timeZone, format);
             }

            if (CarriesOffsetDesignator(text) && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTimeOffset offsetResult))
            {
                return offsetResult;
            }

            if (!DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed))
            {
                throw new ExportColumnException(ColumnLabelPrefix + column.Name + "' has a value that is not a date on row " + row + ".");
            }

            if (timeZone.IsInvalidTime(parsed))
            {
                throw new ExportColumnException(ColumnLabelPrefix + column.Name + "' has a time in a DST gap on row " + row + ".");
            }

            if (timeZone.IsAmbiguousTime(parsed))
            {
                throw new ExportColumnException(ColumnLabelPrefix + column.Name + "' has an ambiguous time on row " + row + ".");
            }

            return new DateTimeOffset(parsed, timeZone.GetUtcOffset(parsed));
        }

        private static DateTimeOffset ParseFormatted(ExportColumn column, string text, int row, TimeZoneInfo timeZone, string format)
        {
            if (DateTime.TryParseExact(text, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime formatted))
            {
                if (formatted.Kind != DateTimeKind.Unspecified)
                {
                    return new DateTimeOffset(formatted.ToUniversalTime(), TimeSpan.Zero);
                }

                DateTime wall = DateTime.SpecifyKind(formatted, DateTimeKind.Unspecified);

                if (timeZone.IsInvalidTime(wall))
                {
                    throw new ExportColumnException(ColumnLabelPrefix + column.Name + "' has a time in a DST gap on row " + row + ".");
                }

                if (timeZone.IsAmbiguousTime(wall))
                {
                    throw new ExportColumnException(ColumnLabelPrefix + column.Name + "' has an ambiguous time on row " + row + ".");
                }

                return new DateTimeOffset(wall, timeZone.GetUtcOffset(wall));
            }

            throw new ExportColumnException(ColumnLabelPrefix + column.Name + "' has a value that is not a date on row " + row + ".");
        }
        /// <param name="text">The date text.</param>
        /// <returns>True when the text ends with a <c>Z</c> or has a <c>+</c> or <c>-</c> offset after the date part.</returns>
        private static bool CarriesOffsetDesignator(string text)
        {
            if (text.EndsWith("Z", StringComparison.Ordinal))
            {
                return true;
            }

            for (int index = 10; index < text.Length; index++)
            {
                if (text[index] == '+' || text[index] == '-')
                {
                    return true;
                }
            }

            return false;
        }
    }
}
