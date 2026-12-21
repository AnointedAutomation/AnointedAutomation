// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Reporting
{
    /// <summary>
    /// Thrown for a caller programming error in a reporting operation, naming the row and field involved.
    /// </summary>
    public sealed class ReportException : Exception
    {
        /// <summary>
        /// Creates a report exception.
        /// </summary>
        /// <param name="row">The 0-based row index of the bad value.</param>
        /// <param name="field">The field name of the bad value.</param>
        /// <exception cref="ArgumentNullException"><paramref name="field"/> is null.</exception>
        public ReportException(int row, string field)
            : base("Row " + row + ", field '" + field + "' contains an invalid value for a numeric aggregate.")
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            Row = row;
            Field = field;
        }

        /// <summary>Gets the field name of the bad value.</summary>
        public string Field { get; }

        /// <summary>Gets the 0-based row index of the bad value.</summary>
        public int Row { get; }
    }
}
