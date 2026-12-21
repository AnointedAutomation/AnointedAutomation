// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;

namespace AnointedAutomation.DocumentProcessing
{
    /// <summary>
    /// A converter that parses a decimal number with the invariant culture.
    /// </summary>
    public sealed class DecimalConverter : IFieldConverter
    {
        /// <summary>
        /// Parses the field text as a decimal with the invariant culture.
        /// </summary>
        /// <param name="text">The trimmed field value text.</param>
        /// <returns>A successful result holding the decimal value, or a failure when the text is not a decimal.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        public ConversionResult Convert(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value))
            {
                return ConversionResult.Success(value);
            }

            return ConversionResult.Failure("The value is not a decimal number in the invariant culture: " + text + ".");
        }
    }
}
