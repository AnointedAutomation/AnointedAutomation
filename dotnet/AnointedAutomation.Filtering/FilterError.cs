// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Filtering
{
    /// <summary>
    /// Kind of filter validation error.
    /// </summary>
    public enum FilterErrorKind
    {
        /// <summary>
        /// UnknownField.
        /// </summary>
        UnknownField = 0,
        /// <summary>
        /// UnsupportedOperator.
        /// </summary>
        UnsupportedOperator = 1,
        /// <summary>
        /// ConversionFailed.
        /// </summary>
        ConversionFailed = 2,
        /// <summary>
        /// WrongValueCount.
        /// </summary>
        WrongValueCount = 3,
        /// <summary>
        /// EmptyGroup.
        /// </summary>
        EmptyGroup = 4,
        /// <summary>
        /// TooDeep.
        /// </summary>
        TooDeep = 5,
    }

    /// <summary>
    /// A single filter validation error.
    /// </summary>
    public sealed class FilterError
    {
        /// <summary>
        /// Creates a new FilterError.
        /// </summary>
        /// <param name="path">The path to the node in the filter tree.</param>
        /// <param name="field">The field name, if applicable.</param>
        /// <param name="kind">The kind of error.</param>
        /// <param name="message">The error message.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="path"/> or <paramref name="message"/> == null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="path"/> or <paramref name="message"/> is whitespace.</exception>
        public FilterError(string path, string? field, FilterErrorKind kind, string message)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("Path must not be whitespace.", nameof(path));
            }

            if (message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }

            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("Message must not be whitespace.", nameof(message));
            }

            Path = path;
            Field = field;
            Kind = kind;
            Message = message;
        }

        /// <summary>
        /// Gets the field name, if applicable.
        /// </summary>
        public string? Field { get; }

        /// <summary>
        /// Gets the kind of error.
        /// </summary>
        public FilterErrorKind Kind { get; }

        /// <summary>
        /// Gets the error message.
        /// </summary>
        public string Message { get; }

        /// <summary>
        /// Gets the path to the node in the filter tree.
        /// </summary>
        public string Path { get; }
    }
}