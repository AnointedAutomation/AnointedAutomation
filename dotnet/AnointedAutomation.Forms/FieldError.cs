// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Forms
{
    /// <summary>
    /// One validation failure: the field id and a machine-readable error code.
    /// </summary>
    public sealed class FieldError
    {
        /// <summary>
        /// Creates a field error.
        /// </summary>
        /// <param name="fieldId">The dot-path id of the failing field.</param>
        /// <param name="code">A <see cref="FormErrorCodes"/> member.</param>
        public FieldError(string fieldId, string code)
        {
            FieldId = fieldId;
            Code = code;
        }

        /// <summary>
        /// A machine-readable error code.
        /// </summary>
        public string Code { get; }

        /// <summary>
        /// The dot-path id of the failing field.
        /// </summary>
        public string FieldId { get; }
    }
}
