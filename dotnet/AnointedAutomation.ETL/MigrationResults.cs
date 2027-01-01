// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace AnointedAutomation.ETL
{
    /// <summary>Evidence for one row outcome.</summary>
    public sealed class RowResult
    {
        /// <summary>Creates a row result.</summary>
        [System.Text.Json.Serialization.JsonConstructor]
        public RowResult(string sourceId, string? targetKey, RowOutcome outcome, string reasonCode, string message, JsonObject? evidence)
        {
            if (string.IsNullOrWhiteSpace(sourceId)) { throw new ArgumentException("The source id must not be empty.", nameof(sourceId)); }
            if (outcome == RowOutcome.Unknown) { throw new ArgumentException("Row outcome must be specified.", nameof(outcome)); }
            if (string.IsNullOrWhiteSpace(reasonCode)) { throw new ArgumentException("The reason code must not be empty.", nameof(reasonCode)); }
            if (string.IsNullOrWhiteSpace(message)) { throw new ArgumentException("The message must not be empty.", nameof(message)); }

            Evidence = evidence;
            Message = message;
            Outcome = outcome;
            ReasonCode = reasonCode;
            SourceId = sourceId;
            TargetKey = targetKey;
        }

        /// <summary>Gets structured evidence without secrets/PII by default.</summary>
        [JsonPropertyOrder(5)] public JsonObject? Evidence { get; }
        /// <summary>Gets safe message.</summary>
        [JsonPropertyOrder(4)] public string Message { get; }
        /// <summary>Gets outcome.</summary>
        [JsonPropertyOrder(2)] public RowOutcome Outcome { get; }
        /// <summary>Gets reason code.</summary>
        [JsonPropertyOrder(3)] public string ReasonCode { get; }
        /// <summary>Gets source id.</summary>
        [JsonPropertyOrder(0)] public string SourceId { get; }
        /// <summary>Gets target key.</summary>
        [JsonPropertyOrder(1)] public string? TargetKey { get; }
    }

    /// <summary>Machine-readable summary for CLI/GUI.</summary>
    public sealed class RunSummary
    {
        /// <summary>Creates a run summary.</summary>
        public RunSummary(RunSummarySpec spec)
        {
            if (spec == null) { throw new ArgumentNullException(nameof(spec)); }
            if (string.IsNullOrWhiteSpace(spec.PlanName)) { throw new ArgumentException("The plan name must not be empty.", nameof(spec)); }
            if (string.IsNullOrWhiteSpace(spec.PlanHash)) { throw new ArgumentException("The plan hash must not be empty.", nameof(spec)); }
            if (string.IsNullOrWhiteSpace(spec.SourceFingerprint)) { throw new ArgumentException("The source fingerprint must not be empty.", nameof(spec)); }
            if (spec.Phase == RunPhase.Unknown) { throw new ArgumentException("The run phase must be specified.", nameof(spec)); }
            if (spec.Rows == null) { throw new ArgumentNullException(nameof(spec)); }
            ValidateCounts(spec);
            Ambiguous = spec.Ambiguous;
            DryRun = spec.DryRun;
            Failed = spec.Failed;
            Phase = spec.Phase;
            PlanHash = spec.PlanHash;
            PlanName = spec.PlanName;
            Quarantined = spec.Quarantined;
            Resumed = spec.Resumed;
            Rows = CopyRows(spec.Rows);
            Skipped = spec.Skipped;
            SourceFingerprint = spec.SourceFingerprint;
            MaxBufferedSourceRecords = spec.MaxBufferedSourceRecords;
            QualityGateReport = spec.QualityGateReport;
            Total = spec.Total;
            Unresolved = spec.Unresolved;
            Written = spec.Written;
        }

        /// <summary>Gets ambiguous count.</summary>
        [JsonPropertyOrder(10)] public int Ambiguous { get; }
        /// <summary>Gets whether this was a dry run.</summary>
        [JsonPropertyOrder(4)] public bool DryRun { get; }
        /// <summary>Gets failed count.</summary>
        [JsonPropertyOrder(11)] public int Failed { get; }
        /// <summary>Gets phase.</summary>
        [JsonPropertyOrder(3)] public RunPhase Phase { get; }
        /// <summary>Gets plan hash.</summary>
        [JsonPropertyOrder(1)] public string PlanHash { get; }
        /// <summary>Gets plan name.</summary>
        [JsonPropertyOrder(0)] public string PlanName { get; }
        /// <summary>Gets quarantined count.</summary>
        [JsonPropertyOrder(9)] public int Quarantined { get; }
        /// <summary>Gets whether this resumed from checkpoint.</summary>
        [JsonPropertyOrder(5)] public bool Resumed { get; }
        /// <summary>Gets row results.</summary>
        [JsonPropertyOrder(13)] public IReadOnlyList<RowResult> Rows { get; }
        /// <summary>Gets skipped count.</summary>
        [JsonPropertyOrder(8)] public int Skipped { get; }
        /// <summary>Gets source fingerprint.</summary>
        [JsonPropertyOrder(2)] public string SourceFingerprint { get; }
        /// <summary>Gets maximum buffered source records.</summary>
        [JsonPropertyOrder(14)] public int MaxBufferedSourceRecords { get; }
        /// <summary>Gets the quality gate report for the evaluated phase, when gates were supplied.</summary>
        [JsonPropertyOrder(15)] public QualityGateReport? QualityGateReport { get; }
        /// <summary>Gets total rows.</summary>
        [JsonPropertyOrder(6)] public int Total { get; }
        /// <summary>Gets unresolved count.</summary>
        [JsonPropertyOrder(12)] public int Unresolved { get; }
        /// <summary>Gets written count.</summary>
        [JsonPropertyOrder(7)] public int Written { get; }

        private static IReadOnlyList<RowResult> CopyRows(IReadOnlyList<RowResult> rows)
        {
            List<RowResult> copy = new List<RowResult>(rows.Count);
            for (int i = 0; i < rows.Count; i++)
            {
                RowResult row = rows[i];
                if (row == null) { throw new ArgumentException("The row results contain a null entry.", nameof(rows)); }
                copy.Add(row);
            }

            return new ReadOnlyCollection<RowResult>(copy);
        }

        private static void ValidateCounts(RunSummarySpec spec)
        {
            if (spec.Total < 0 || spec.Written < 0 || spec.Skipped < 0 || spec.Quarantined < 0 || spec.Ambiguous < 0 || spec.Failed < 0 || spec.Unresolved < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(spec), "Counts must not be negative.");
            }

            int accounted = spec.Written + spec.Skipped + spec.Quarantined + spec.Ambiguous + spec.Failed + spec.Unresolved;
            if (accounted != spec.Total)
            {
                throw new ArgumentException("Run summary counts must account for every row exactly once.");
            }
        }
    }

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
        /// <summary>Gets or sets the quality gate report for the evaluated phase.</summary>
        public QualityGateReport? QualityGateReport { get; set; }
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

    /// <summary>Checkpoint for resumable apply.</summary>
    public sealed class MigrationCheckpoint
    {
        /// <summary>Creates checkpoint.</summary>
        [System.Text.Json.Serialization.JsonConstructor]
        public MigrationCheckpoint(string planHash, string sourceFingerprint, string lastCommittedSourceId, IReadOnlyList<RowResult> rows)
        {
            if (string.IsNullOrWhiteSpace(planHash)) { throw new ArgumentException("The plan hash must not be empty.", nameof(planHash)); }
            if (string.IsNullOrWhiteSpace(sourceFingerprint)) { throw new ArgumentException("The source fingerprint must not be empty.", nameof(sourceFingerprint)); }
            if (string.IsNullOrWhiteSpace(lastCommittedSourceId)) { throw new ArgumentException("The last committed source id must not be empty.", nameof(lastCommittedSourceId)); }
            if (rows == null) { throw new ArgumentNullException(nameof(rows)); }

            List<RowResult> copy = new List<RowResult>(rows.Count);
            for (int i = 0; i < rows.Count; i++)
            {
                RowResult row = rows[i];
                if (row == null) { throw new ArgumentException("The checkpoint rows contain a null entry.", nameof(rows)); }
                copy.Add(row);
            }

            LastCommittedSourceId = lastCommittedSourceId;
            PlanHash = planHash;
            Rows = new ReadOnlyCollection<RowResult>(copy);
            SourceFingerprint = sourceFingerprint;
        }

        /// <summary>Gets last committed source id.</summary>
        [JsonPropertyOrder(2)] public string LastCommittedSourceId { get; }
        /// <summary>Gets plan hash.</summary>
        [JsonPropertyOrder(0)] public string PlanHash { get; }
        /// <summary>Gets committed row outcomes.</summary>
        [JsonPropertyOrder(3)] public IReadOnlyList<RowResult> Rows { get; }
        /// <summary>Gets source fingerprint.</summary>
        [JsonPropertyOrder(1)] public string SourceFingerprint { get; }
    }
}
