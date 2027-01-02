// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{
    /// <summary>A working row with its stable sequence number.</summary>
    internal sealed class RowSequence
    {
        public RowSequence(long sequence, JsonObject row)
        {
            Sequence = sequence;
            Row = row;
        }

        public JsonObject Row { get; }

        public long Sequence { get; }
    }
}
