// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.Reporting
{
    /// <summary>
    /// Formats a cell value for output without changing the underlying value.
    /// </summary>
    public sealed class ReportFormatter
    {
        private readonly CultureInfo culture;
        private readonly IReadOnlyDictionary<string, string>? formatByHeader;

        /// <summary>
        /// Creates a formatter.
        /// </summary>
        /// <param name="culture">The culture used to format numbers and dates. Not null.</param>
        /// <param name="formatByHeader">Per-header custom format strings, or null.</param>
        /// <exception cref="ArgumentNullException"><paramref name="culture"/> is null.</exception>
        public ReportFormatter(CultureInfo culture, IReadOnlyDictionary<string, string>? formatByHeader)
        {
            if (culture == null)
            {
                throw new ArgumentNullException(nameof(culture));
            }

            this.culture = culture;
            this.formatByHeader = formatByHeader;
        }

        /// <summary>
        /// Formats a cell value for the given header. A null value renders as an empty string.
        /// </summary>
        /// <param name="value">The cell value, or null.</param>
        /// <param name="header">The column header. Not null or blank.</param>
        /// <returns>The formatted cell text, or an empty string when <paramref name="value"/> is null.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="header"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="header"/> is blank.</exception>
        public string Format(object? value, string header)
        {
            ValidateHeader(header);

            if (value == null)
            {
                return string.Empty;
            }

            string? format = ResolveFormat(header);
            if (format != null)
            {
                return string.Format(culture, "{0:" + format + "}", value);
            }

            return FormatValue(value);
        }

        private string FormatValue(object value)
        {
            Type type = value.GetType();
            if (type == typeof(decimal))
            {
                return ((decimal)value).ToString(culture);
            }

            if (type == typeof(int))
            {
                return ((int)value).ToString(culture);
            }

            if (type == typeof(long))
            {
                return ((long)value).ToString(culture);
            }

            if (typeof(IFormattable).IsAssignableFrom(type))
            {
                return ((IFormattable)value).ToString(null, culture);
            }

            string? text = value.ToString();
            if (text == null)
            {
                return string.Empty;
            }

            return text;
        }

        private string? ResolveFormat(string header)
        {
            if (formatByHeader == null)
            {
                return null;
            }

            string? format = null;
            formatByHeader.TryGetValue(header, out format);
            return format;
        }

        private static void ValidateHeader(string header)
        {
            if (header == null)
            {
                throw new ArgumentNullException(nameof(header));
            }

            if (header.Length == 0 || header.Trim().Length == 0)
            {
                throw new ArgumentException("A header must not be blank.", nameof(header));
            }
        }
    }
}
