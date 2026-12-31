// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Templating
{
    /// <summary>
    /// Thrown when a template source cannot be parsed, with the 1-based line and column of the offending tag.
    /// </summary>
    public sealed class TemplateSyntaxException : Exception
    {
        /// <summary>
        /// Creates a syntax error with the source position of the offending tag.
        /// </summary>
        /// <param name="message">What is wrong with the template, including the bad tag text.</param>
        /// <param name="line">The 1-based line of the offending tag.</param>
        /// <param name="column">The 1-based column of the offending tag.</param>
        /// <exception cref="ArgumentException"><paramref name="message"/> is null or white space.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="line"/> or <paramref name="column"/> is less than 1.</exception>
        public TemplateSyntaxException(string message, int line, int column)
            : base(CheckMessage(message))
        {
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

            Line = line;
            Column = column;
        }

        /// <summary>Gets the 1-based column of the offending tag.</summary>
        public int Column { get; }

        /// <summary>Gets the 1-based line of the offending tag.</summary>
        public int Line { get; }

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
                throw new ArgumentException("A syntax error needs a message.", nameof(message));
            }

            return message;
        }
    }
}
