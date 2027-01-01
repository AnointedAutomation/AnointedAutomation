// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;
using System.Linq;

namespace AnointedAutomation.ETL
{
    /// <summary>Parsing of export dates with explicit time zone handling.</summary>
    public static class ExportDateTime
    {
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

            TimeZoneInfo? matched = TimeZoneInfo.GetSystemTimeZones().FirstOrDefault(candidate => string.Equals(candidate.Id, timeZoneId, StringComparison.Ordinal));
            if (matched == null)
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
            string? timeZoneId = column.TimeZone;
            if (timeZoneId == null)
            {
                throw new ArgumentException("A Date column must declare a time zone.");
            }

            TimeZoneInfo timeZone = ResolveTimeZone(timeZoneId);

            if (CarriesOffsetDesignator(text) && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTimeOffset offsetResult))
            {
                return offsetResult;
            }

            if (!DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed))
            {
                throw new ExportColumnException("Column '" + column.Name + "' has a value that is not a date: '" + text + "'.");
            }

            return new DateTimeOffset(parsed, timeZone.GetUtcOffset(parsed));
        }

        /// <summary>Proves whether the text carries an explicit UTC offset designator.</summary>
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
