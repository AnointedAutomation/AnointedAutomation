// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{

    /// <summary>One record of an export: its 1-based line and its fields.</summary>
    internal sealed class CsvRow
    {
        /// <summary>Creates a row.</summary>
        /// <param name="line">The 1-based line in the file.</param>
        /// <param name="fields">The fields, in order.</param>
        internal CsvRow(int line, IReadOnlyList<string> fields)
        {
            this.line = line;
            this.Fields = fields;
        }

        /// <summary>The fields, in order.</summary>
        internal IReadOnlyList<string> Fields { get; }

        /// <summary>The 1-based line in the file.</summary>
        internal int line { get; }
    }
}
