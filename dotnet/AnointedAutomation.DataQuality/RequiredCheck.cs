// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// Requires a field to be present and non-whitespace. Null, empty or whitespace reports code <c>missing</c>.
    /// </summary>
    public sealed class RequiredCheck : IFieldCheck
    {
        /// <summary>
        /// Creates a required check for one field.
        /// </summary>
        /// <param name="field">The field that must be present.</param>
        /// <exception cref="ArgumentNullException"><paramref name="field"/> is null.</exception>
        public RequiredCheck(string field)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            Field = field;
        }

        /// <summary>Gets the field this check applies to.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Field { get; }

        /// <summary>Gets the short name of this check: <c>required</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string RuleId
        {
            get { return "required"; }
        }

        /// <summary>
        /// Checks one value. Null, empty or whitespace reports <c>missing</c>; anything else passes.
        /// </summary>
        /// <param name="value">The field value to check, or null.</param>
        /// <returns><c>missing</c> when the value is null, empty or whitespace, or null when it passes.</returns>
        public string? Check(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "missing";
            }

            return null;
        }
    }
}
