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
    /// <summary>The outcome of one backfill partition.</summary>
    public sealed class IncrementalBackfillPartitionResult
    {
        /// <summary>Creates a partition result.</summary>
        /// <param name="partitionIndex">Zero-based partition index.</param>
        /// <param name="lowerBoundExclusive">Partition lower bound.</param>
        /// <param name="upperBoundInclusive">Partition upper bound.</param>
        /// <param name="recordsRead">Records returned by the source.</param>
        /// <param name="written">Rows written.</param>
        /// <param name="skipped">Rows skipped by dedupe, version or dry run.</param>
        /// <param name="quarantined">Rows quarantined.</param>
        /// <param name="failed">Rows that failed.</param>
        /// <param name="unresolved">Rows with unknown write outcomes.</param>
        /// <param name="tombstones">Explicit tombstones reported but not deleted.</param>
        /// <param name="verified">True when every written row was read back.</param>
        /// <param name="checkpointAdvanced">True when the partition was checkpointed.</param>
        public IncrementalBackfillPartitionResult(int partitionIndex, IncrementalCursor lowerBoundExclusive, IncrementalCursor upperBoundInclusive, int recordsRead, int written, int skipped, int quarantined, int failed, int unresolved, int tombstones, bool verified, bool checkpointAdvanced)
        {
            if (recordsRead < 0 || written < 0 || skipped < 0 || quarantined < 0 || failed < 0 || unresolved < 0 || tombstones < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(recordsRead), "Counts must not be negative.");
            }

            if (written + skipped + quarantined + failed + unresolved + tombstones != recordsRead)
            {
                throw new ArgumentException("Partition counts must account for every record exactly once.");
            }

            PartitionIndex = partitionIndex;
            LowerBoundExclusive = lowerBoundExclusive;
            UpperBoundInclusive = upperBoundInclusive;
            RecordsRead = recordsRead;
            Written = written;
            Skipped = skipped;
            Quarantined = quarantined;
            Failed = failed;
            Unresolved = unresolved;
            Tombstones = tombstones;
            Verified = verified;
            CheckpointAdvanced = checkpointAdvanced;
        }

        /// <summary>Gets the zero-based partition index.</summary>
        public int PartitionIndex { get; }

        /// <summary>Gets the partition lower bound.</summary>
        public IncrementalCursor LowerBoundExclusive { get; }

        /// <summary>Gets the partition upper bound.</summary>
        public IncrementalCursor UpperBoundInclusive { get; }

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

        /// <summary>Gets whether every written row was read back.</summary>
        public bool Verified { get; }

        /// <summary>Gets whether the partition was checkpointed.</summary>
        public bool CheckpointAdvanced { get; }
    }

}
