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
    /// <summary>Machine-readable summary of an incremental run.</summary>
    public sealed class IncrementalRunSummary
    {
        /// <summary>Creates a summary.</summary>
        /// <param name="spec">Summary values.</param>
        public IncrementalRunSummary(IncrementalRunSummarySpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (string.IsNullOrWhiteSpace(spec.PlanName))
            {
                throw new ArgumentException("The plan name must not be empty.", nameof(spec));
            }

            if (string.IsNullOrWhiteSpace(spec.PlanHash))
            {
                throw new ArgumentException("The plan hash must not be empty.", nameof(spec));
            }

            if (string.IsNullOrWhiteSpace(spec.SourceFingerprint))
            {
                throw new ArgumentException("The source fingerprint must not be empty.", nameof(spec));
            }

            if (spec.Windows == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            int accounted = spec.Written + spec.Skipped + spec.Quarantined + spec.Failed + spec.Unresolved + spec.Tombstones;
            if (accounted != spec.RecordsRead)
            {
                throw new ArgumentException("Incremental summary counts must account for every record exactly once.");
            }

            int windowRecords = 0;
            for (int i = 0; i < spec.Windows.Count; i++)
            {
                IncrementalWindowResult window = spec.Windows[i];
                if (window == null)
                {
                    throw new ArgumentException("The window results contain a null entry.", nameof(spec));
                }

                windowRecords += window.RecordsRead;
            }

            if (windowRecords != spec.RecordsRead)
            {
                throw new ArgumentException("Window records must sum to the total records read.");
            }

            PlanHash = spec.PlanHash;
            PlanName = spec.PlanName;
            SourceFingerprint = spec.SourceFingerprint;
            WatermarkBefore = spec.WatermarkBefore;
            WatermarkAfter = spec.WatermarkAfter;
            Resumed = spec.Resumed;
            DryRun = spec.DryRun;
            Completed = spec.Completed;
            VerificationSucceeded = spec.VerificationSucceeded;
            CheckpointSaved = spec.CheckpointSaved;
            ChangeDataCaptureMode = IncrementalChangeDataCaptureMode.PollingOnly;
            ClaimsCompleteCdc = false;
            RecordsRead = spec.RecordsRead;
            Written = spec.Written;
            Skipped = spec.Skipped;
            Quarantined = spec.Quarantined;
            Failed = spec.Failed;
            Unresolved = spec.Unresolved;
            Tombstones = spec.Tombstones;
            WindowsProcessed = spec.Windows.Count;
            BlockingReason = spec.BlockingReason;
            Rows = spec.Rows;
            TombstoneRows = spec.TombstoneRows;
            Windows = spec.Windows;
        }

        /// <summary>Gets the plan name.</summary>
        public string PlanName { get; }

        /// <summary>Gets the incremental plan hash.</summary>
        public string PlanHash { get; }

        /// <summary>Gets the source fingerprint.</summary>
        public string SourceFingerprint { get; }

        /// <summary>Gets the watermark before the run, or null when there was none.</summary>
        public IncrementalCursor? WatermarkBefore { get; }

        /// <summary>Gets the watermark after the run, equal to the before value when it did not advance.</summary>
        public IncrementalCursor? WatermarkAfter { get; }

        /// <summary>Gets whether the run resumed from a checkpoint.</summary>
        public bool Resumed { get; }

        /// <summary>Gets whether the run was a dry run.</summary>
        public bool DryRun { get; }

        /// <summary>Gets whether the live watermark advanced and the window was verified.</summary>
        public bool Completed { get; }

        /// <summary>Gets whether target read-back verification succeeded.</summary>
        public bool VerificationSucceeded { get; }

        /// <summary>Gets whether the checkpoint was saved after this run.</summary>
        public bool CheckpointSaved { get; }

        /// <summary>Gets the capture mode; polling runs always report PollingOnly.</summary>
        public IncrementalChangeDataCaptureMode ChangeDataCaptureMode { get; }

        /// <summary>Gets whether this run claims complete change data capture; always false for polling.</summary>
        public bool ClaimsCompleteCdc { get; }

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

        /// <summary>Gets the number of windows processed.</summary>
        public int WindowsProcessed { get; }

        /// <summary>Gets why the run did not advance, or null when it completed.</summary>
        public string? BlockingReason { get; }

        /// <summary>Gets per-row outcomes for the run.</summary>
        public IReadOnlyList<RowResult> Rows { get; }

        /// <summary>Gets explicit tombstones reported by this run; they are not deletes.</summary>
        public IReadOnlyList<RowResult> TombstoneRows { get; }

        /// <summary>Gets per-window accounting.</summary>
        public IReadOnlyList<IncrementalWindowResult> Windows { get; }
    }

}
