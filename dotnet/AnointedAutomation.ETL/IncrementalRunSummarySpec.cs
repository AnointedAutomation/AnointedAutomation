// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{
    /// <summary>Input for <see cref="IncrementalRunSummary"/>.</summary>
    public sealed class IncrementalRunSummarySpec
    {
        /// <summary>Gets or sets blocking reason.</summary>
        public string? BlockingReason { get; set; }

        /// <summary>Gets or sets whether the run resumed from a checkpoint.</summary>
        public bool Resumed { get; set; }

        /// <summary>Gets or sets dry run.</summary>
        public bool DryRun { get; set; }

        /// <summary>Gets or sets whether the run completed.</summary>
        public bool Completed { get; set; }

        /// <summary>Gets or sets failed rows.</summary>
        public int Failed { get; set; }

        /// <summary>Gets or sets the plan hash.</summary>
        public string PlanHash { get; set; } = string.Empty;

        /// <summary>Gets or sets the plan name.</summary>
        public string PlanName { get; set; } = string.Empty;

        /// <summary>Gets or sets quarantined rows.</summary>
        public int Quarantined { get; set; }

        /// <summary>Gets or sets read-back verification succeeded.</summary>
        public bool VerificationSucceeded { get; set; }

        /// <summary>Gets or sets whether the checkpoint was saved.</summary>
        public bool CheckpointSaved { get; set; }

        /// <summary>Gets or sets the source fingerprint.</summary>
        public string SourceFingerprint { get; set; } = string.Empty;

        /// <summary>Gets or sets skipped rows.</summary>
        public int Skipped { get; set; }

        /// <summary>Gets or sets tombstones.</summary>
        public int Tombstones { get; set; }

        /// <summary>Gets or sets unresolved rows.</summary>
        public int Unresolved { get; set; }

        /// <summary>Gets or sets written rows.</summary>
        public int Written { get; set; }

        /// <summary>Gets or sets the watermark before the run.</summary>
        public IncrementalCursor? WatermarkBefore { get; set; }

        /// <summary>Gets or sets the watermark after the run.</summary>
        public IncrementalCursor? WatermarkAfter { get; set; }

        /// <summary>Gets or sets per-row outcomes.</summary>
        public IReadOnlyList<RowResult> Rows { get; set; } = Array.Empty<RowResult>();

        /// <summary>Gets or sets reported tombstones; they are not deletes.</summary>
        public IReadOnlyList<RowResult> TombstoneRows { get; set; } = Array.Empty<RowResult>();

        /// <summary>Gets or sets per-window results.</summary>
        public IReadOnlyList<IncrementalWindowResult> Windows { get; set; } = Array.Empty<IncrementalWindowResult>();

        /// <summary>Gets or sets records read.</summary>
        public int RecordsRead { get; set; }
    }

}
