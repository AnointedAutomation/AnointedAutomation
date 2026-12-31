// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.Filtering
{
    /// <summary>
    /// One validation error found while walking a filter or sort tree.
    /// </summary>
    public sealed class ValidationError
    {
        /// <summary>
        /// Creates one validation error.
        /// </summary>
        /// <param name="path">The path into the tree, for example <c>root/1/0</c>.</param>
        /// <param name="field">The field name, when the error is about a field.</param>
        /// <param name="kind">The error kind, for example <c>UnknownField</c>.</param>
        /// <param name="message">The human-readable message.</param>
        public ValidationError(string path, string field, string kind, string message)
        {
            Path = path;
            Field = field;
            Kind = kind;
            Message = message;
        }

        /// <summary>Gets the field name, when the error is about a field.</summary>
        public string Field { get; }

        /// <summary>Gets the error kind, for example <c>UnknownField</c>.</summary>
        public string Kind { get; }

        /// <summary>Gets the human-readable message.</summary>
        public string Message { get; }

        /// <summary>Gets the path into the tree, for example <c>root/1/0</c>.</summary>
        public string Path { get; }
    }

    /// <summary>
    /// Thrown when a filter or sort tree fails validation. Carries every error found in a single walk.
    /// </summary>
    public sealed class FilterValidationException : Exception
    {
        /// <summary>
        /// Creates the exception from the errors found during validation.
        /// </summary>
        /// <param name="errors">Every error found; must not be null or empty.</param>
        /// <exception cref="ArgumentNullException"><paramref name="errors"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="errors"/> is empty.</exception>
        public FilterValidationException(IReadOnlyList<ValidationError> errors)
        {
            if (errors == null)
            {
                throw new ArgumentNullException(nameof(errors), "The validation errors must not be null.");
            }

            if (errors.Count == 0)
            {
                throw new ArgumentException("The validation errors must not be empty.", nameof(errors));
            }

            Errors = errors;
        }

        /// <summary>Gets every error found during validation.</summary>
        public IReadOnlyList<ValidationError> Errors { get; }

        /// <summary>Gets the exception message.</summary>
        public override string Message => FormatMessage(Errors);

        private static string FormatMessage(IReadOnlyList<ValidationError> errors)
        {
            StringBuilder text = new();
            text.Append("The filter or sort tree failed validation:");
            text.Append(Environment.NewLine);
            foreach (ValidationError error in errors)
            {
                text.Append("  ");
                text.Append(error.Path);
                text.Append(" field=");
                text.Append(error.Field);
                text.Append(" kind=");
                text.Append(error.Kind);
                text.Append(": ");
                text.Append(error.Message);
                text.Append(Environment.NewLine);
            }

            return text.ToString();
        }
    }
}
