// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// Checks that a field parses as a decimal within an inclusive range. A null value passes. Codes are
    /// <c>not-a-number</c> and <c>out-of-range</c>.
    /// </summary>
    public sealed class DecimalRangeCheck : IFieldCheck
    {
        /// <summary>
        /// Creates a decimal range check for one field.
        /// </summary>
        /// <param name="field">The field to check.</param>
        /// <param name="min">The inclusive minimum allowed value.</param>
        /// <param name="max">The inclusive maximum allowed value.</param>
        /// <exception cref="ArgumentNullException"><paramref name="field"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="min"/> is greater than <paramref name="max"/>.</exception>
        public DecimalRangeCheck(string field, decimal min, decimal max)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            if (min > max)
            {
                throw new ArgumentException("The minimum must not be greater than the maximum.", nameof(min));
            }

            Field = field;
            Min = min;
            Max = max;
        }

        /// <summary>Gets the field this check applies to.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Field { get; }

        /// <summary>Gets the inclusive maximum allowed value.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public decimal Max { get; }

        /// <summary>Gets the inclusive minimum allowed value.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public decimal Min { get; }

        /// <summary>Gets the short name of this check: <c>decimal-range</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string RuleId
        {
            get { return "decimal-range"; }
        }

        /// <summary>
        /// Checks one value. Null passes. A value that does not parse as a decimal reports <c>not-a-number</c>,
        /// and a value outside [<see cref="Min"/>, <see cref="Max"/>] reports <c>out-of-range</c>.
        /// </summary>
        /// <param name="value">The field value to check, or null.</param>
        /// <returns>The failure code, or null when the value passes.</returns>
        public string? Check(string? value)
        {
            if (value == null)
            {
                return null;
            }

            if (!decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal number))
            {
                return "not-a-number";
            }

            if (number < Min || number > Max)
            {
                return "out-of-range";
            }

            return null;
        }
    }
}
