// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Optimization
{
    /// <summary>Compatibility shim. Use <see cref="AnointedAutomation.ETL.ChunkDataReader"/>.</summary>
    public sealed class ChunkDataReader : AnointedAutomation.ETL.ChunkDataReader
    {
        /// <summary>Creates a reader over the supplied column metadata and rows.</summary>
        public ChunkDataReader(string[] columnNames, Type[] columnTypes, List<object?[]> rows)
            : base(columnNames, columnTypes, rows)
        {
        }
    }
}
