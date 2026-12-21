// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance.Import
{
    /// <summary>One record of a CSV export: its 1-based file line and its cells, in column order.</summary>
    public sealed class CsvRow
    {
        /// <summary>Creates a row.</summary>
        /// <param name="LineNumber">The 1-based line in the file where the record starts. At least 1.</param>
        /// <param name="Cells">The cells, in order. Not null.</param>
        /// <exception cref="ArgumentException">The line is below 1.</exception>
        /// <exception cref="ArgumentNullException">The cell list is null.</exception>
        public CsvRow(int LineNumber, IReadOnlyList<string> Cells)
        {
            if (LineNumber < 1)
            {
                throw new ArgumentException("A CSV row line is 1-based.", nameof(LineNumber));
            }
            if (Cells == null)
            {
                throw new ArgumentNullException(nameof(Cells));
            }

            this.LineNumber = LineNumber;
            this.Cells = Cells;
        }

        /// <summary>The cells, in column order.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<string> Cells { get; }

        /// <summary>The 1-based line in the file where the record starts.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public int LineNumber { get; }
    }
}
