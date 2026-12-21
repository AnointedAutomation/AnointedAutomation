// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.DocumentProcessing
{
    /// <summary>
    /// The definition of one field to extract: its name, the line label that starts it, whether it is required and the
    /// converter that turns the raw text into a value.
    /// </summary>
    public sealed class FieldDefinition
    {
        /// <summary>
        /// Creates a field definition.
        /// </summary>
        /// <param name="fieldName">The name used in the result. Must not be empty or whitespace.</param>
        /// <param name="label">The label that starts a matching line, matched ordinal and case-sensitive before a colon. Must not be empty or whitespace.</param>
        /// <param name="required">True when a missing label is reported as a <c>missing-required</c> problem.</param>
        /// <param name="converter">The converter for the field text.</param>
        /// <exception cref="ArgumentNullException"><paramref name="fieldName"/>, <paramref name="label"/> or <paramref name="converter"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="fieldName"/> or <paramref name="label"/> is empty or whitespace.</exception>
        public FieldDefinition(string fieldName, string label, bool required, IFieldConverter converter)
        {
            if (fieldName == null)
            {
                throw new ArgumentNullException(nameof(fieldName));
            }

            if (string.IsNullOrWhiteSpace(fieldName))
            {
                throw new ArgumentException("The field name must not be empty or whitespace.", nameof(fieldName));
            }

            if (label == null)
            {
                throw new ArgumentNullException(nameof(label));
            }

            if (string.IsNullOrWhiteSpace(label))
            {
                throw new ArgumentException("The label must not be empty or whitespace.", nameof(label));
            }

            if (converter == null)
            {
                throw new ArgumentNullException(nameof(converter));
            }

            FieldName = fieldName;
            Label = label;
            Required = required;
            Converter = converter;
        }

        /// <summary>
        /// The converter for the field text.
        /// </summary>
        public IFieldConverter Converter { get; }

        /// <summary>
        /// The name used in the extraction result.
        /// </summary>
        public string FieldName { get; }

        /// <summary>
        /// The label that starts a matching line.
        /// </summary>
        public string Label { get; }

        /// <summary>
        /// True when a missing label is reported as a <c>missing-required</c> problem.
        /// </summary>
        public bool Required { get; }
    }
}
