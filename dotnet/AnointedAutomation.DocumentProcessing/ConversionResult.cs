// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DocumentProcessing
{
    /// <summary>
    /// The outcome of a field converter: either a value or the reason the text could not be converted.
    /// </summary>
    public sealed class ConversionResult
    {
        /// <summary>Creates a conversion outcome; used by the factory members.</summary>
        /// <param name="succeeded">Whether the conversion worked.</param>
        /// <param name="value">The converted value, or null when there is none.</param>
        /// <param name="errorMessage">Why the conversion failed, or null on success.</param>
        private ConversionResult(bool succeeded, object? value, string? errorMessage)
        {
            Succeeded = succeeded;
            Value = value;
            ErrorMessage = errorMessage;
        }

        /// <summary>
        /// The reason the text could not be converted when <see cref="Succeeded"/> is false; otherwise null.
        /// </summary>
        public string? ErrorMessage { get; }

        /// <summary>
        /// True when the text converted to a value; false when it did not.
        /// </summary>
        public bool Succeeded { get; }

        /// <summary>
        /// The converted value when <see cref="Succeeded"/> is true; otherwise null.
        /// </summary>
        public object? Value { get; }

        /// <summary>
        /// Creates a failed result with the reason the conversion failed.
        /// </summary>
        /// <param name="errorMessage">The reason the conversion failed. Must not be empty or whitespace.</param>
        /// <returns>A failed conversion result.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="errorMessage"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="errorMessage"/> is empty or whitespace.</exception>
        public static ConversionResult Failure(string errorMessage)
        {
            if (errorMessage == null)
            {
                throw new ArgumentNullException(nameof(errorMessage));
            }

            if (string.IsNullOrWhiteSpace(errorMessage))
            {
                throw new ArgumentException("The failure message must not be empty or whitespace.", nameof(errorMessage));
            }

            return new ConversionResult(false, null, errorMessage);
        }

        /// <summary>
        /// Creates a successful result holding the converted value.
        /// </summary>
        /// <param name="value">The converted value. Must not be null; use <see cref="Failure"/> when there is no value.</param>
        /// <returns>A successful conversion result.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="value"/> is null.</exception>
        public static ConversionResult Success(object value)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            return new ConversionResult(true, value, null);
        }
    }
}
