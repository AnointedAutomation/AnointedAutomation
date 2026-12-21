// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.DocumentProcessing
{
    /// <summary>
    /// One field extracted from a document: the converted value, the raw text it came from and its original line number.
    /// </summary>
    public sealed class ExtractedField
    {
        /// <summary>
        /// Creates an extracted field.
        /// </summary>
        /// <param name="fieldName">The field name from the definition.</param>
        /// <param name="value">The converted value.</param>
        /// <param name="rawText">The trimmed field value text.</param>
        /// <param name="lineNumber">The 1-based line number the value was read from.</param>
        internal ExtractedField(string fieldName, object value, string rawText, int lineNumber)
        {
            FieldName = fieldName;
            Value = value;
            RawText = rawText;
            LineNumber = lineNumber;
        }

        /// <summary>
        /// The field name from the definition.
        /// </summary>
        public string FieldName { get; }

        /// <summary>
        /// The 1-based line number the value was read from.
        /// </summary>
        public int LineNumber { get; }

        /// <summary>
        /// The trimmed field value text as it appeared on the line.
        /// </summary>
        public string RawText { get; }

        /// <summary>
        /// The converted value.
        /// </summary>
        public object Value { get; }
    }
}
