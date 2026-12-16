// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DocumentProcessing
{
    /// <summary>
    /// A converter that keeps the field text as a string.
    /// </summary>
    public sealed class TextConverter : IFieldConverter
    {
        /// <summary>
        /// Returns the field text unchanged as a string.
        /// </summary>
        /// <param name="text">The trimmed field value text.</param>
        /// <returns>A successful result holding <paramref name="text"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        public ConversionResult Convert(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            return ConversionResult.Success(text);
        }
    }
}
