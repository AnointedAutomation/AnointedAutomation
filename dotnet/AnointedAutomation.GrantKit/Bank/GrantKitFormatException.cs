// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.GrantKit.Bank
{
    /// <summary>
    /// A bank file that parses as JSON but breaks the bank format: an unknown property, another schema version, a
    /// word count that does not match its text, or a value of the wrong type. The message names the JSON path, and
    /// <see cref="Line"/> and <see cref="Column"/> carry the position when the reader knows it.
    /// </summary>
    public sealed class GrantKitFormatException : Exception
    {
        /// <summary>Creates a format error.</summary>
        /// <param name="message">What is wrong, with the JSON path in it.</param>
        /// <param name="path">The JSON path of the value, for example <c>answers[2].colour</c>.</param>
        /// <param name="line">The one-based line of the value, or 0 when the position is unknown.</param>
        /// <param name="column">The one-based column of the value, or 0 when the position is unknown.</param>
        public GrantKitFormatException(string message, string path, int line, int column)
            : base(message)
        {
            Path = path;
            Line = line;
            Column = column;
        }

        /// <summary>The JSON path of the value that broke the format.</summary>
        public string Path { get; }

        /// <summary>The one-based line of the value, or 0 when the position is unknown.</summary>
        public int Line { get; }

        /// <summary>The one-based column of the value, or 0 when the position is unknown.</summary>
        public int Column { get; }
    }
}
