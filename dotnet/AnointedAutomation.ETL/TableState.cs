// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.RulesEngine;

namespace AnointedAutomation.ETL
{
    /// <summary>The working table state passed between steps: schema, spillable rows, field origins and producers.</summary>
    internal sealed class TableState : IDisposable
    {
        public TableState(DataSchema schema, RowStore rows, Dictionary<string, List<string>> origins, Dictionary<string, string> producers)
        {
            Schema = schema;
            Rows = rows;
            Origins = origins;
            Producers = producers;
        }

        public Dictionary<string, List<string>> Origins { get; }

        public Dictionary<string, string> Producers { get; }

        public RowStore Rows { get; }

        public DataSchema Schema { get; }

        public void Dispose()
        {
            Rows.Dispose();
        }
    }
}
