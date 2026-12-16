// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// Checks that a field parses as a decimal within an inclusive range. A null value passes.
    /// </summary>
    public sealed class DecimalRangeCheck : IFieldCheck
    {
        /// <summary>Gets the short name of this check: <c>decimal-range</c>.</summary>
        public string Name
        {
            get { return "decimal-range"; }
        }

        /// <summary>Gets the field this check applies to.</summary>
        public string Field { get; }

        /// <summary>Gets the inclusive minimum allowed value.</summary>
        public decimal Min { get; }

        /// <summary>Gets the inclusive maximum allowed value.</summary>
        public decimal Max { get; }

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

        /// <summary>
        /// Checks one value. Null passes. A value that does not parse as a decimal, or that falls outside
        /// [<see cref="Min"/>, <see cref="Max"/>], reports a finding.
        /// </summary>
        /// <param name="value">The field value to check, or null.</param>
        /// <returns>A finding when the value fails the check, or null when it passes.</returns>
        public QualityFinding? Check(string? value)
        {
            if (value == null)
            {
                return null;
            }

            if (!decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal number))
            {
                return new QualityFinding(Name, Field, "not-a-decimal", string.Format("Field '{0}' value '{1}' is not a decimal.", Field, value), QualitySeverity.Error);
            }

            if (number < Min || number > Max)
            {
                return new QualityFinding(Name, Field, "out-of-range", string.Format("Field '{0}' value {1} is outside [{2}, {3}].", Field, number, Min, Max), QualitySeverity.Error);
            }

            return null;
        }
    }
}
