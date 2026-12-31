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
    /// <summary>Input for <see cref="IncrementalBackfillSummary"/>.</summary>
    public sealed class IncrementalBackfillSummarySpec
    {
        /// <summary>Gets or sets blocking reason.</summary>
        public string? BlockingReason { get; set; }

        /// <summary>Gets or sets whether the run was canceled.</summary>
        public bool Canceled { get; set; }

        /// <summary>Gets or sets whether the run was a dry run.</summary>
        public bool DryRun { get; set; }

        /// <summary>Gets or sets whether the whole range completed.</summary>
        public bool Completed { get; set; }

        /// <summary>Gets or sets failed rows.</summary>
        public int Failed { get; set; }

        /// <summary>Gets or sets the backfill hash.</summary>
        public string BackfillHash { get; set; } = string.Empty;

        /// <summary>Gets or sets the end cursor.</summary>
        public IncrementalCursor EndInclusive { get; set; } = null!;

        /// <summary>Gets or sets the number of failed partitions.</summary>
        public int PartitionsFailed { get; set; }

        /// <summary>Gets or sets the number of partitions.</summary>
        public int PartitionsTotal { get; set; }

        /// <summary>Gets or sets the number of completed partitions.</summary>
        public int PartitionsCompleted { get; set; }

        /// <summary>Gets or sets the plan name.</summary>
        public string PlanName { get; set; } = string.Empty;

        /// <summary>Gets or sets quarantined rows.</summary>
        public int Quarantined { get; set; }

        /// <summary>Gets or sets read-back verification succeeded.</summary>
        public bool VerificationSucceeded { get; set; }

        /// <summary>Gets or sets the source fingerprint.</summary>
        public string SourceFingerprint { get; set; } = string.Empty;

        /// <summary>Gets or sets skipped rows.</summary>
        public int Skipped { get; set; }

        /// <summary>Gets or sets the start cursor.</summary>
        public IncrementalCursor StartExclusive { get; set; } = null!;

        /// <summary>Gets or sets tombstones.</summary>
        public int Tombstones { get; set; }

        /// <summary>Gets or sets unresolved rows.</summary>
        public int Unresolved { get; set; }

        /// <summary>Gets or sets written rows.</summary>
        public int Written { get; set; }

        /// <summary>Gets or sets records read.</summary>
        public int RecordsRead { get; set; }

        /// <summary>Gets or sets whether the checkpoint was saved.</summary>
        public bool CheckpointSaved { get; set; }

        /// <summary>Gets or sets the live watermark before the backfill.</summary>
        public IncrementalCursor? LiveWatermarkBefore { get; set; }

        /// <summary>Gets or sets the live watermark after the backfill.</summary>
        public IncrementalCursor? LiveWatermarkAfter { get; set; }

        /// <summary>Gets or sets per-row outcomes.</summary>
        public IReadOnlyList<RowResult> Rows { get; set; } = Array.Empty<RowResult>();

        /// <summary>Gets or sets reported tombstones.</summary>
        public IReadOnlyList<RowResult> TombstoneRows { get; set; } = Array.Empty<RowResult>();

        /// <summary>Gets or sets per-partition results.</summary>
        public IReadOnlyList<IncrementalBackfillPartitionResult> Partitions { get; set; } = Array.Empty<IncrementalBackfillPartitionResult>();
    }

}
