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
    /// <summary>Machine-readable summary of an approved historical backfill. It never advances the live watermark.</summary>
    public sealed class IncrementalBackfillSummary
    {
        /// <summary>Creates a summary.</summary>
        /// <param name="spec">Summary values.</param>
        public IncrementalBackfillSummary(IncrementalBackfillSummarySpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (string.IsNullOrWhiteSpace(spec.PlanName))
            {
                throw new ArgumentException("The plan name must not be empty.", nameof(spec));
            }

            if (string.IsNullOrWhiteSpace(spec.BackfillHash))
            {
                throw new ArgumentException("The backfill hash must not be empty.", nameof(spec));
            }

            if (string.IsNullOrWhiteSpace(spec.SourceFingerprint))
            {
                throw new ArgumentException("The source fingerprint must not be empty.", nameof(spec));
            }

            if (spec.Partitions == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            int accounted = spec.Written + spec.Skipped + spec.Quarantined + spec.Failed + spec.Unresolved + spec.Tombstones;
            if (accounted != spec.RecordsRead)
            {
                throw new ArgumentException("Backfill summary counts must account for every record exactly once.");
            }

            ValidatePartitionsSum(spec.Partitions, spec.RecordsRead, spec.Written);

            PlanName = spec.PlanName;
            BackfillHash = spec.BackfillHash;
            SourceFingerprint = spec.SourceFingerprint;
            StartExclusive = spec.StartExclusive;
            EndInclusive = spec.EndInclusive;
            PartitionsTotal = spec.Partitions.Count;
            PartitionsCompleted = spec.PartitionsCompleted;
            PartitionsFailed = spec.PartitionsFailed;
            RecordsRead = spec.RecordsRead;
            Written = spec.Written;
            Skipped = spec.Skipped;
            Quarantined = spec.Quarantined;
            Failed = spec.Failed;
            Unresolved = spec.Unresolved;
            Tombstones = spec.Tombstones;
            Completed = spec.Completed;
            Canceled = spec.Canceled;
            DryRun = spec.DryRun;
            VerificationSucceeded = spec.VerificationSucceeded;
            CheckpointSaved = spec.CheckpointSaved;
            LiveWatermarkBefore = spec.LiveWatermarkBefore;
            LiveWatermarkAfter = spec.LiveWatermarkAfter;
            BlockingReason = spec.BlockingReason;
            Rows = spec.Rows;
            TombstoneRows = spec.TombstoneRows;
            Partitions = spec.Partitions;
        }

        /// <summary>Validates that partition counts sum to the summary totals.</summary>
        private static void ValidatePartitionsSum(IReadOnlyList<IncrementalBackfillPartitionResult> partitions, int recordsRead, int written)
        {
            if (partitions == null)
            {
                throw new ArgumentNullException(nameof(partitions));
            }

            int partitionRecords = 0;
            int partitionWritten = 0;
            for (int i = 0; i < partitions.Count; i++)
            {
                IncrementalBackfillPartitionResult partition = partitions[i];
                if (partition == null)
                {
                    throw new ArgumentException("The partition results contain a null entry.", nameof(partitions));
                }

                partitionRecords += partition.RecordsRead;
                partitionWritten += partition.Written;
            }

            if (partitionRecords != recordsRead || partitionWritten != written)
            {
                throw new ArgumentException("Partition results must sum to the summary totals.");
            }
        }

        /// <summary>Gets the plan name.</summary>
        public string PlanName { get; }

        /// <summary>Gets the backfill plan hash.</summary>
        public string BackfillHash { get; }

        /// <summary>Gets the source fingerprint.</summary>
        public string SourceFingerprint { get; }

        /// <summary>Gets the first excluded cursor.</summary>
        public IncrementalCursor StartExclusive { get; }

        /// <summary>Gets the last included cursor.</summary>
        public IncrementalCursor EndInclusive { get; }

        /// <summary>Gets the number of partitions.</summary>
        public int PartitionsTotal { get; }

        /// <summary>Gets the number of fully verified partitions.</summary>
        public int PartitionsCompleted { get; }

        /// <summary>Gets the number of partitions that blocked completion.</summary>
        public int PartitionsFailed { get; }

        /// <summary>Gets records returned by the source.</summary>
        public int RecordsRead { get; }

        /// <summary>Gets rows written.</summary>
        public int Written { get; }

        /// <summary>Gets rows skipped by dedupe, version or dry run.</summary>
        public int Skipped { get; }

        /// <summary>Gets rows quarantined.</summary>
        public int Quarantined { get; }

        /// <summary>Gets rows that failed.</summary>
        public int Failed { get; }

        /// <summary>Gets rows with unknown write outcomes.</summary>
        public int Unresolved { get; }

        /// <summary>Gets explicit tombstones reported but not deleted.</summary>
        public int Tombstones { get; }

        /// <summary>Gets whether the whole approved range was verified.</summary>
        public bool Completed { get; }

        /// <summary>Gets whether the run was canceled.</summary>
        public bool Canceled { get; }

        /// <summary>Gets whether the run was a dry run.</summary>
        public bool DryRun { get; }

        /// <summary>Gets whether target read-back verification succeeded.</summary>
        public bool VerificationSucceeded { get; }

        /// <summary>Gets whether the backfill checkpoint was saved.</summary>
        public bool CheckpointSaved { get; }

        /// <summary>Gets the live watermark before the backfill, or null.</summary>
        public IncrementalCursor? LiveWatermarkBefore { get; }

        /// <summary>Gets the live watermark after the backfill; it must equal the before value.</summary>
        public IncrementalCursor? LiveWatermarkAfter { get; }

        /// <summary>Gets why the backfill did not complete, or null when it did.</summary>
        public string? BlockingReason { get; }

        /// <summary>Gets per-row outcomes.</summary>
        public IReadOnlyList<RowResult> Rows { get; }

        /// <summary>Gets reported tombstones; they are not deletes.</summary>
        public IReadOnlyList<RowResult> TombstoneRows { get; }

        /// <summary>Gets per-partition accounting.</summary>
        public IReadOnlyList<IncrementalBackfillPartitionResult> Partitions { get; }
    }

}
