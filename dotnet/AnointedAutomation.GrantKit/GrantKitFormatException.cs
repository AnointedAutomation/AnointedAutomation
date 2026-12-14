// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Globalization;

namespace AnointedAutomation.GrantKit
{
    /// <summary>
    /// A file the kit read is not valid, with the position of the problem. Line and column are 1-based; 0 means the
    /// position is unknown.
    /// </summary>
    public sealed class GrantKitFormatException : FormatException
    {
        /// <summary>Creates the exception for one position in one file.</summary>
        /// <param name="message">What is wrong. Not blank.</param>
        /// <param name="line">The 1-based line, or 0 when unknown.</param>
        /// <param name="column">The 1-based column, or 0 when unknown.</param>
        /// <exception cref="ArgumentException"><paramref name="message"/> is blank, or a position is negative.</exception>
        public GrantKitFormatException(string message, int line, int column)
            : base(Format(message, line, column))
        {
            this.line = line;
            this.column = column;
        }

        /// <summary>The 1-based line, or 0 when unknown.</summary>
        public int line { get; }

        /// <summary>The 1-based column, or 0 when unknown.</summary>
        public int column { get; }

        private static string Format(string message, int line, int column)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("A format error needs a message.", nameof(message));
            }
            if (line < 0)
            {
                throw new ArgumentException("A line number cannot be negative, not " + line + ".", nameof(line));
            }
            if (column < 0)
            {
                throw new ArgumentException("A column number cannot be negative, not " + column + ".", nameof(column));
            }
            return "line " + line.ToString(CultureInfo.InvariantCulture)
                + ", column " + column.ToString(CultureInfo.InvariantCulture)
                + ": " + message;
        }
    }
}
