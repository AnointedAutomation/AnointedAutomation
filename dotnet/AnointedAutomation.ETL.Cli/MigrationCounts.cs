// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json.Serialization;

namespace AnointedAutomation.ETL.Cli
{

    /// <summary>Per-run counts.</summary>
    public sealed class MigrationCounts
    {
        /// <summary>Gets or sets the failed row count.</summary>
        public int Failed { get; set; }

        /// <summary>Gets or sets the quarantined row count.</summary>
        public int Quarantined { get; set; }

        /// <summary>Gets or sets the skipped row count.</summary>
        public int Skipped { get; set; }

        /// <summary>Gets or sets the source row count.</summary>
        public int SourceRows { get; set; }

        /// <summary>Gets or sets the unknown-outcome row count.</summary>
        public int Unknown { get; set; }

        /// <summary>Gets or sets the written row count.</summary>
        public int Written { get; set; }
    }
}
