// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DocumentProcessing
{
    /// <summary>
    /// Converts the raw text of a labeled field into a typed value, or reports why it cannot.
    /// </summary>
    public interface IFieldConverter
    {
        /// <summary>
        /// Converts the raw text of one field.
        /// </summary>
        /// <param name="text">The trimmed field value text. Never null.</param>
        /// <returns>The converted value, or the reason the text is not valid.</returns>
        ConversionResult Convert(string text);
    }
}
