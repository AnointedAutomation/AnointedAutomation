// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// Checks one field of a text record and reports a finding when it fails. A null value passes unless the check
    /// itself requires a value (for example <see cref="RequiredCheck"/>).
    /// </summary>
    public interface IFieldCheck
    {
        /// <summary>Gets the short name of this check.</summary>
        string Name { get; }

        /// <summary>Gets the field this check applies to.</summary>
        string Field { get; }

        /// <summary>
        /// Checks one value.
        /// </summary>
        /// <param name="value">The field value to check, or null.</param>
        /// <returns>A finding when the value fails the check, or null when it passes.</returns>
        QualityFinding? Check(string? value);
    }
}
