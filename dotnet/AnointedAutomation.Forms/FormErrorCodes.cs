// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Forms
{
    /// <summary>
    /// Machine-readable error codes returned by form validation.
    /// </summary>
    public static class FormErrorCodes
    {
        /// <summary>
        /// A number or date is above the maximum.
        /// </summary>
        public const string AboveMax = "above-max";
        /// <summary>
        /// A number or date is below the minimum.
        /// </summary>
        public const string BelowMin = "below-min";
        /// <summary>
        /// A choice value is not one of the allowed choices.
        /// </summary>
        public const string InvalidChoice = "invalid-choice";
        /// <summary>
        /// A date value does not parse as <c>yyyy-MM-dd</c>.
        /// </summary>
        public const string InvalidDate = "invalid-date";
        /// <summary>
        /// A required field was not supplied.
        /// </summary>
        public const string Required = "required";
        /// <summary>
        /// A text value is longer than the maximum length.
        /// </summary>
        public const string TooLong = "too-long";
        /// <summary>
        /// A text value is shorter than the minimum length.
        /// </summary>
        public const string TooShort = "too-short";
        /// <summary>
        /// The supplied JSON value has the wrong type for the field.
        /// </summary>
        public const string Type = "type";
        /// <summary>
        /// A supplied leaf path is not a field id and not a parent of one.
        /// </summary>
        public const string UnknownField = "unknown-field";
    }
}
