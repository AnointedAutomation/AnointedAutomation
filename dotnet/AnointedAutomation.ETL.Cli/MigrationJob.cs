// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json.Serialization;

namespace AnointedAutomation.ETL.Cli
{

    /// <summary>A persisted migration job.</summary>
    public sealed class MigrationJob
    {
        /// <summary>Gets or sets the counts.</summary>
        public MigrationCounts Counts { get; set; } = new MigrationCounts();

        /// <summary>Gets or sets the created time (UTC).</summary>
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

        /// <summary>Gets or sets the error message.</summary>
        public string? Error { get; set; }

        /// <summary>Gets or sets the last processed source index.</summary>
        public int LastProcessedIndex { get; set; }

        /// <summary>Gets or sets the plan digest.</summary>
        public string PlanDigest { get; set; } = string.Empty;

        /// <summary>Gets or sets the plan file path.</summary>
        public string PlanPath { get; set; } = string.Empty;

        /// <summary>Gets or sets the stable run id.</summary>
        public string RunId { get; set; } = string.Empty;

        /// <summary>Gets or sets the source checksum.</summary>
        public string SourceChecksum { get; set; } = string.Empty;

        /// <summary>Gets or sets the job status.</summary>
        public MigrationJobStatus Status { get; set; } = MigrationJobStatus.Pending;

        /// <summary>Gets or sets the target checksum after run.</summary>
        public string TargetChecksum { get; set; } = string.Empty;

        /// <summary>Gets or sets the updated time (UTC).</summary>
        public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    }
}