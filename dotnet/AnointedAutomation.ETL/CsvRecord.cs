// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AnointedAutomation.ETL
{
    /// <summary>One CSV record: its cells in deterministic column order, plus the logical row and physical line it came from.</summary>
    public sealed class CsvRecord
    {
        /// <summary>Creates a record.</summary>
        /// <param name="logicalRow">The 1-based record number (the header is row 1).</param>
        /// <param name="physicalLine">The 1-based physical line the record starts on.</param>
        /// <param name="cells">The cells, in column order. Not null.</param>
        public CsvRecord(int logicalRow, int physicalLine, IReadOnlyList<string> cells)
        {
            LogicalRow = logicalRow;
            PhysicalLine = physicalLine;
            Cells = new ReadOnlyCollection<string>(new List<string>(cells));
        }

        /// <summary>The 1-based record number.</summary>
        public int LogicalRow { get; }

        /// <summary>The 1-based physical line the record starts on.</summary>
        public int PhysicalLine { get; }

        /// <summary>The cells, in column order.</summary>
        public IReadOnlyList<string> Cells { get; }
    }
}
