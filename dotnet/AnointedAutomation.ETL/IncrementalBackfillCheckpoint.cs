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
    /// <summary>A persisted backfill checkpoint. It never carries the live watermark.</summary>
    public sealed class IncrementalBackfillCheckpoint : IncrementalCheckpointBase
    {
        /// <summary>Creates a checkpoint.</summary>
        /// <param name="backfillHash">Backfill plan hash.</param>
        /// <param name="sourceFingerprint">Source fingerprint.</param>
        /// <param name="lastCompletedPartitionEnd">End cursor of the last fully verified partition.</param>
        /// <param name="appliedVersions">Applied source id to canonical version text.</param>
        /// <param name="completed">True when the whole range was verified.</param>
        /// <param name="completedPartitions">Partitions that were fully verified, in order.</param>
        public IncrementalBackfillCheckpoint(string backfillHash, string sourceFingerprint, IncrementalCursor lastCompletedPartitionEnd, IReadOnlyDictionary<string, string> appliedVersions, bool completed, IReadOnlyList<IncrementalBackfillPartitionResult> completedPartitions) : base(appliedVersions)
        {
            if (string.IsNullOrWhiteSpace(backfillHash))
            {
                throw new ArgumentException("The backfill hash must not be empty.", nameof(backfillHash));
            }

            if (string.IsNullOrWhiteSpace(sourceFingerprint))
            {
                throw new ArgumentException("The source fingerprint must not be empty.", nameof(sourceFingerprint));
            }

            if (lastCompletedPartitionEnd == null)
            {
                throw new ArgumentNullException(nameof(lastCompletedPartitionEnd));
            }

            if (completedPartitions == null)
            {
                throw new ArgumentNullException(nameof(completedPartitions));
            }

            List<IncrementalBackfillPartitionResult> partitionCopy = CopyPartitions(completedPartitions);

            BackfillHash = backfillHash;
            SourceFingerprint = sourceFingerprint;
            LastCompletedPartitionEnd = lastCompletedPartitionEnd;
            Completed = completed;
            CompletedPartitions = new ReadOnlyCollection<IncrementalBackfillPartitionResult>(partitionCopy);
        }

        /// <summary>Gets the backfill plan hash.</summary>
        public string BackfillHash { get; }

        /// <summary>Gets the source fingerprint.</summary>
        public string SourceFingerprint { get; }

        /// <summary>Gets the end cursor of the last fully verified partition.</summary>
        public IncrementalCursor LastCompletedPartitionEnd { get; }

        /// <summary>Gets whether the whole backfill range was verified.</summary>
        public bool Completed { get; }

        /// <summary>Gets partitions that were fully verified, in order.</summary>
        public IReadOnlyList<IncrementalBackfillPartitionResult> CompletedPartitions { get; }

        /// <summary>Copies and validates completed partitions.</summary>
        private static List<IncrementalBackfillPartitionResult> CopyPartitions(IReadOnlyList<IncrementalBackfillPartitionResult> completedPartitions)
        {
            if (completedPartitions == null)
            {
                throw new ArgumentNullException(nameof(completedPartitions));
            }

            List<IncrementalBackfillPartitionResult> copy = new List<IncrementalBackfillPartitionResult>(completedPartitions.Count);
            for (int i = 0; i < completedPartitions.Count; i++)
            {
                if (completedPartitions[i] == null)
                {
                    throw new ArgumentException("The completed partitions contain a null entry.", nameof(completedPartitions));
                }

                copy.Add(completedPartitions[i]);
            }

            return copy;
        }
    }

}
