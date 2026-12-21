// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;

namespace AnointedAutomation.DocumentProcessing
{
    /// <summary>
    /// A converter that parses a date with one exact format and the invariant culture.
    /// </summary>
    public sealed class DateConverter : IFieldConverter
    {
        private readonly string exactFormat;

        /// <summary>
        /// Creates a date converter with the exact format to parse.
        /// </summary>
        /// <param name="exactFormat">The exact date format, for example <c>yyyy-MM-dd</c>. Must not be empty or whitespace.</param>
        /// <exception cref="ArgumentNullException"><paramref name="exactFormat"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="exactFormat"/> is empty or whitespace.</exception>
        public DateConverter(string exactFormat)
        {
            if (exactFormat == null)
            {
                throw new ArgumentNullException(nameof(exactFormat));
            }

            if (string.IsNullOrWhiteSpace(exactFormat))
            {
                throw new ArgumentException("The date format must not be empty or whitespace.", nameof(exactFormat));
            }

            this.exactFormat = exactFormat;
        }

        /// <summary>
        /// The exact date format this converter parses with.
        /// </summary>
        public string ExactFormat
        {
            get { return exactFormat; }
        }

        /// <summary>
        /// Parses the field text as a date with <see cref="ExactFormat"/> and the invariant culture.
        /// </summary>
        /// <param name="text">The trimmed field value text.</param>
        /// <returns>A successful result holding the date, or a failure when the text does not match the format.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        public ConversionResult Convert(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (DateOnly.TryParseExact(
                text,
                exactFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateOnly value))
            {
                return ConversionResult.Success(value);
            }

            return ConversionResult.Failure("The value is not a date in the format " + exactFormat + ": " + text + ".");
        }
    }
}
