// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json.Nodes;

namespace AnointedAutomation.DataMapper
{
    /// <summary>
    /// Represents the result of a value conversion attempt.
    /// </summary>
    public readonly struct ConversionResult
    {
        private readonly bool _success;
        private readonly string? _reason;
        private readonly JsonNode? _value;

        /// <summary>Creates a conversion outcome; used by the factory members.</summary>
        /// <param name="success">Whether the conversion worked.</param>
        /// <param name="value">The converted value, or null when there is none.</param>
        /// <param name="reason">Why the conversion failed, or null on success.</param>
        private ConversionResult(bool success, JsonNode? value, string? reason)
        {
            _success = success;
            _value = value;
            _reason = reason;
        }

        /// <summary>
        /// Gets a value indicating whether the conversion succeeded.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public bool IsSuccess
        {
            get { return _success; }
        }

        /// <summary>
        /// Gets the failure reason if the conversion failed; otherwise, null.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? Reason
        {
            get { return _reason; }
        }

        /// <summary>
        /// Gets the converted value if the conversion succeeded; otherwise, null.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public JsonNode? Value
        {
            get { return _value; }
        }

        /// <summary>
        /// Creates a failed conversion result with the given reason.
        /// </summary>
        /// <param name="reason">The reason for the conversion failure. Must not be null or whitespace.</param>
        /// <returns>A failed <see cref="ConversionResult"/>.</returns>
        /// <exception cref="ArgumentException"><paramref name="reason"/> is null or whitespace.</exception>
        public static ConversionResult Failure(string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new ArgumentException("The failure reason must not be null or whitespace.", nameof(reason));
            }

            return new ConversionResult(false, null, reason);
        }

        /// <summary>
        /// Creates a successful conversion result with the given value.
        /// </summary>
        /// <param name="value">The converted value. May be null.</param>
        /// <returns>A successful <see cref="ConversionResult"/>.</returns>
        public static ConversionResult Success(JsonNode? value)
        {
            return new ConversionResult(true, value, null);
        }
    }
}