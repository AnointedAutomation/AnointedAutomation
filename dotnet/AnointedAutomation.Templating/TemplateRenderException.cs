// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Templating
{
    /// <summary>
    /// Thrown when rendering fails: a missing key in strict mode, or a value that cannot be formatted as text.
    /// </summary>
    public sealed class TemplateRenderException : Exception
    {
        /// <summary>
        /// Creates a render error naming the variable path and the source position of the tag that failed.
        /// </summary>
        /// <param name="message">What failed during rendering.</param>
        /// <param name="path">The dotted variable path that failed.</param>
        /// <param name="line">The 1-based line of the tag that failed.</param>
        /// <param name="column">The 1-based column of the tag that failed.</param>
        /// <exception cref="ArgumentException"><paramref name="message"/> or <paramref name="path"/> is null or white space.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="line"/> or <paramref name="column"/> is less than 1.</exception>
        public TemplateRenderException(string message, string path, int line, int column)
            : base(CheckMessage(message))
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A render error needs a variable path.", nameof(path));
            }

            if (line < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(line),
                    line,
                    "The line must be 1 or greater, but it is " + line + ".");
            }

            if (column < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(column),
                    column,
                    "The column must be 1 or greater, but it is " + column + ".");
            }

            Path = path;
            Line = line;
            Column = column;
        }

        /// <summary>Gets the 1-based column of the tag that failed.</summary>
        public int Column { get; }

        /// <summary>Gets the 1-based line of the tag that failed.</summary>
        public int Line { get; }

        /// <summary>Gets the dotted variable path that failed.</summary>
        public string Path { get; }

        /// <summary>
        /// Checks the message before it is passed to the base class.
        /// </summary>
        /// <param name="message">The error message.</param>
        /// <returns>The message.</returns>
        /// <exception cref="ArgumentException">The message is null or white space.</exception>
        private static string CheckMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("A render error needs a message.", nameof(message));
            }

            return message;
        }
    }
}
