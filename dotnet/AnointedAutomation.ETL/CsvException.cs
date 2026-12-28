// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.ETL
{
    /// <summary>Thrown when a CSV stream cannot be parsed: malformed quoting, a quoted field that is never closed, text after a closing quote,
    /// or a row whose cell count does not match the declared column count.</summary>
    public sealed class CsvException : Exception
    {
        /// <summary>Creates the exception.</summary>
        /// <param name="logicalRow">The 1-based logical row the error is on, or 0 when unknown.</param>
        /// <param name="physicalLine">The 1-based physical line the error is on, or 0 when unknown.</param>
        /// <param name="message">What is wrong. Not null or blank.</param>
        public CsvException(int logicalRow, int physicalLine, string message)
            : base(FormatMessage(logicalRow, physicalLine, message))
        {
            LogicalRow = logicalRow;
            PhysicalLine = physicalLine;
        }

        /// <summary>Creates the exception with an inner exception.</summary>
        /// <param name="logicalRow">The 1-based logical row the error is on, or 0 when unknown.</param>
        /// <param name="physicalLine">The 1-based physical line the error is on, or 0 when unknown.</param>
        /// <param name="message">What is wrong. Not null or blank.</param>
        /// <param name="innerException">The underlying exception.</param>
        public CsvException(int logicalRow, int physicalLine, string message, Exception innerException)
            : base(FormatMessage(logicalRow, physicalLine, message), innerException)
        {
            LogicalRow = logicalRow;
            PhysicalLine = physicalLine;
        }

        /// <summary>The 1-based logical row the error is on.</summary>
        public int LogicalRow { get; }

        /// <summary>The 1-based physical line the error is on.</summary>
        public int PhysicalLine { get; }

        private static string FormatMessage(int logicalRow, int physicalLine, string message)
        {
            return string.Concat(
                "row ", logicalRow.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ", line ", physicalLine.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ": ", message);
        }
    }
}
