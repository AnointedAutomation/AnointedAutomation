// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DataQuality
{
    /// <summary>
    /// Checks one field of a text record and reports a code when it fails. A null value passes unless the check
    /// itself requires a value (for example <see cref="RequiredCheck"/>).
    /// </summary>
    public interface IFieldCheck
    {
        /// <summary>Gets the field this check applies to.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        string Field { get; }

        /// <summary>Gets the stable id of this check, used as the finding rule id.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        string RuleId { get; }

        /// <summary>
        /// Checks one value.
        /// </summary>
        /// <param name="value">The field value to check, or null.</param>
        /// <returns>The stable failure code when the value fails the check, or null when it passes.</returns>
        string? Check(string? value);
    }
}
