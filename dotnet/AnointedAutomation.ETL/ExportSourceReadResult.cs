// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;


namespace AnointedAutomation.ETL
{
    /// <summary>The result of reading an export file: the neutral records and the dropped sensitive columns.</summary>
    public sealed class ExportSourceReadResult
    {
        /// <summary>Creates the result.</summary>
        /// <param name="records">The parsed neutral records, in file order.</param>
        /// <param name="droppedColumns">The sensitive columns that were present in the file and dropped at parse time.</param>
        public ExportSourceReadResult(IReadOnlyList<ExportRecord> records, IReadOnlyList<string> droppedColumns)
        {
            Records = records;
            DroppedColumns = droppedColumns;
        }

        /// <summary>Gets the parsed neutral records, in file order.</summary>
        public IReadOnlyList<ExportRecord> Records { get; }

        /// <summary>Gets the sensitive columns that were present in the file and dropped at parse time.</summary>
        public IReadOnlyList<string> DroppedColumns { get; }
    }

}
