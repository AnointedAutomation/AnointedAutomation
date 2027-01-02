// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace AnointedAutomation.ETL
{

    /// <summary>Input for <see cref="RunSummary"/>.</summary>
    public sealed class RunSummarySpec
    {
        /// <summary>Gets or sets ambiguous.</summary>
        public int Ambiguous { get; set; }
        /// <summary>Gets or sets dry run.</summary>
        public bool DryRun { get; set; }
        /// <summary>Gets or sets failed.</summary>
        public int Failed { get; set; }
        /// <summary>Gets or sets phase.</summary>
        public RunPhase Phase { get; set; }
        /// <summary>Gets or sets plan hash.</summary>
        public string PlanHash { get; set; } = string.Empty;
        /// <summary>Gets or sets plan name.</summary>
        public string PlanName { get; set; } = string.Empty;
        /// <summary>Gets or sets quarantined.</summary>
        public int Quarantined { get; set; }
        /// <summary>Gets or sets resumed.</summary>
        public bool Resumed { get; set; }
        /// <summary>Gets or sets rows.</summary>
        public IReadOnlyList<RowResult> Rows { get; set; } = Array.Empty<RowResult>();
        /// <summary>Gets or sets skipped.</summary>
        public int Skipped { get; set; }
        /// <summary>Gets or sets source fingerprint.</summary>
        public string SourceFingerprint { get; set; } = string.Empty;
        /// <summary>Gets or sets max buffered source records.</summary>
        public int MaxBufferedSourceRecords { get; set; }
        /// <summary>Gets or sets total.</summary>
        public int Total { get; set; }
        /// <summary>Gets or sets unresolved.</summary>
        public int Unresolved { get; set; }
        /// <summary>Gets or sets written.</summary>
        public int Written { get; set; }
    }
}
