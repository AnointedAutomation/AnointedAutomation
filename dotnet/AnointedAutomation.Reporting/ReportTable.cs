// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.Reporting
{
    /// <summary>
    /// The result of <see cref="ReportBuilder.Build"/>: headers and rows of cell values.
    /// </summary>
    public sealed class ReportTable
    {
        internal ReportTable(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<object?>> rows)
        {
            Headers = headers;
            Rows = rows;
        }

        /// <summary>Gets the column headers, in column order.</summary>
        public IReadOnlyList<string> Headers { get; }

        /// <summary>Gets one row per group, each row holding one cell per column, in input group order.</summary>
        public IReadOnlyList<IReadOnlyList<object?>> Rows { get; }
    }
}
