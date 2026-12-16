// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Forms
{
    /// <summary>
    /// The kind of data a form field accepts.
    /// </summary>
    public enum FieldKind
    {
        /// <summary>
        /// Free text.
        /// </summary>
        Text,
        /// <summary>
        /// A number read as a decimal.
        /// </summary>
        Number,
        /// <summary>
        /// A true or false value.
        /// </summary>
        Boolean,
        /// <summary>
        /// A date in <c>yyyy-MM-dd</c> form.
        /// </summary>
        Date,
        /// <summary>
        /// One value from a fixed choice list.
        /// </summary>
        Choice
    }
}
