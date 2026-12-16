// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// Requires a field to be present and non-empty. Null or an empty string reports a finding.
    /// </summary>
    public sealed class RequiredCheck : IFieldCheck
    {
        /// <summary>Gets the short name of this check: <c>required</c>.</summary>
        public string Name
        {
            get { return "required"; }
        }

        /// <summary>Gets the field this check applies to.</summary>
        public string Field { get; }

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

        /// <summary>
        /// Checks one value. Null or empty reports a finding; anything else passes.
        /// </summary>
        /// <param name="value">The field value to check, or null.</param>
        /// <returns>A finding when the value is null or empty, or null when it passes.</returns>
        public QualityFinding? Check(string? value)
        {
            if (value == null || value.Length == 0)
            {
                return new QualityFinding(Name, Field, "required", string.Format("Field '{0}' is required.", Field), QualitySeverity.Error);
            }

            return null;
        }
    }
}
