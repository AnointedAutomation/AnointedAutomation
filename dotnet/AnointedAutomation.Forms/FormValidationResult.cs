// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.Forms
{
    /// <summary>
    /// The immutable result of validating a form submission against a schema.
    /// </summary>
    public sealed class FormValidationResult
    {
        /// <summary>
        /// Creates a validation result.
        /// </summary>
        /// <param name="isValid">True when there are no errors.</param>
        /// <param name="errors">The field errors, ordered by schema field order then unknown fields in document order.</param>
        public FormValidationResult(bool isValid, IReadOnlyList<FieldError> errors)
        {
            IsValid = isValid;
            Errors = errors;
        }

        /// <summary>
        /// True when the submission passed every check.
        /// </summary>
        public bool IsValid { get; }

        /// <summary>
        /// The field errors, ordered by schema field order then unknown fields in document order.
        /// </summary>
        public IReadOnlyList<FieldError> Errors { get; }
    }
}
