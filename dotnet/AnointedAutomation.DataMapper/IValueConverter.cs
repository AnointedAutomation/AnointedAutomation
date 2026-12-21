// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Text.Json.Nodes;

namespace AnointedAutomation.DataMapper
{
    /// <summary>
    /// Represents a value converter that transforms a source JSON value into a target JSON value.
    /// </summary>
    public interface IValueConverter
    {
        /// <summary>
        /// Gets the name of this converter, used for identification in errors.
        /// </summary>
        string Name
        {
            get;
        }

        /// <summary>
        /// Converts the given source value into a target value.
        /// </summary>
        /// <param name="value">The source value to convert. May be null.</param>
        /// <returns>A <see cref="ConversionResult"/> indicating success or failure.</returns>
        ConversionResult Convert(JsonNode? value);
    }
}