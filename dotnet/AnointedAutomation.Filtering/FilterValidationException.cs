// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Filtering
{
    /// <summary>
    /// Exception thrown when a filter tree fails validation.
    /// </summary>
    public sealed class FilterValidationException : Exception
    {
        /// <summary>
        /// Creates a new FilterValidationException.
        /// </summary>
        /// <param name="errors">The validation errors.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="errors"/> == null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="errors"/> is empty.</exception>
        public FilterValidationException(IReadOnlyList<FilterError> errors)
            : base(BuildMessage(errors))
        {
            if (errors == null)
            {
                throw new ArgumentNullException(nameof(errors));
            }

            if (errors.Count == 0)
            {
                throw new ArgumentException("Errors must not be empty.", nameof(errors));
            }

            Errors = errors;
        }

        /// <summary>
        /// Gets the validation errors.
        /// </summary>
        public IReadOnlyList<FilterError> Errors { get; }

        private static string BuildMessage(IReadOnlyList<FilterError>? errors)
        {
            if (errors == null || errors.Count == 0)
            {
                return "Filter validation failed.";
            }

            return "Filter validation failed with " + errors.Count.ToString() + " error(s). First error: " + errors[0].Path + " - " + errors[0].Message;
        }
    }
}