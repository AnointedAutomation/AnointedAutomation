// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{
    /// <summary>In-memory checkpoint store for tests/local runs.</summary>
    public sealed class InMemoryCheckpointStore : ICheckpointStore
    {
        private sealed class StoredCheckpoint
        {
            public Dictionary<string, int> Index = new Dictionary<string, int>(StringComparer.Ordinal);
            public string LastCommittedSourceId = string.Empty;
            public string PlanHash = string.Empty;
            public List<RowResult> Rows = new List<RowResult>();
            public string SourceFingerprint = string.Empty;
        }

        private sealed class StoredIncrementalCheckpoint
        {
            public Dictionary<string, string> AppliedVersions = new Dictionary<string, string>(StringComparer.Ordinal);
            public string PlanHash = string.Empty;
            public string SourceFingerprint = string.Empty;
            public IncrementalCursor Watermark = null!;
        }

        private sealed class StoredBackfillCheckpoint
        {
            public bool Completed;
            public Dictionary<string, string> AppliedVersions = new Dictionary<string, string>(StringComparer.Ordinal);
            public string BackfillHash = string.Empty;
            public List<IncrementalBackfillPartitionResult> CompletedPartitions = new List<IncrementalBackfillPartitionResult>();
            public IncrementalCursor LastCompletedPartitionEnd = null!;
            public string SourceFingerprint = string.Empty;
        }

        private readonly Dictionary<string, StoredBackfillCheckpoint> backfillCheckpoints = new Dictionary<string, StoredBackfillCheckpoint>(StringComparer.Ordinal);
        private readonly Dictionary<string, StoredCheckpoint> checkpoints = new Dictionary<string, StoredCheckpoint>(StringComparer.Ordinal);
        private readonly object gate = new object();
        private readonly Dictionary<string, StoredIncrementalCheckpoint> incrementalCheckpoints = new Dictionary<string, StoredIncrementalCheckpoint>(StringComparer.Ordinal);

        /// <summary>Loads checkpoint.</summary>
        public Task<MigrationCheckpoint?> LoadAsync(string planHash, string sourceFingerprint, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(planHash)) { throw new ArgumentException("The plan hash must not be empty.", nameof(planHash)); }
            if (string.IsNullOrWhiteSpace(sourceFingerprint)) { throw new ArgumentException("The source fingerprint must not be empty.", nameof(sourceFingerprint)); }

            lock (gate)
            {
                StoredCheckpoint? stored;
                if (!checkpoints.TryGetValue(Key(planHash, sourceFingerprint), out stored))
                {
                    return Task.FromResult<MigrationCheckpoint?>(null);
                }

                List<RowResult> copy = new List<RowResult>(stored.Rows.Count);
                for (int i = 0; i < stored.Rows.Count; i++) { copy.Add(stored.Rows[i]); }
                return Task.FromResult<MigrationCheckpoint?>(new MigrationCheckpoint(stored.PlanHash, stored.SourceFingerprint, stored.LastCommittedSourceId, copy));
            }
        }

        /// <summary>Saves checkpoint.</summary>
        public Task SaveAsync(MigrationCheckpoint checkpoint, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (checkpoint == null) { throw new ArgumentNullException(nameof(checkpoint)); }

            lock (gate)
            {
                StoredCheckpoint stored = new StoredCheckpoint
                {
                    PlanHash = checkpoint.PlanHash,
                    SourceFingerprint = checkpoint.SourceFingerprint,
                    LastCommittedSourceId = checkpoint.LastCommittedSourceId
                };
                for (int i = 0; i < checkpoint.Rows.Count; i++)
                {
                    RowResult row = checkpoint.Rows[i];
                    if (stored.Index.ContainsKey(row.SourceId))
                    {
                        stored.Rows[stored.Index[row.SourceId]] = row;
                    }
                    else
                    {
                        stored.Index[row.SourceId] = stored.Rows.Count;
                        stored.Rows.Add(row);
                    }
                }

                checkpoints[Key(checkpoint.PlanHash, checkpoint.SourceFingerprint)] = stored;
            }

            return Task.CompletedTask;
        }

        /// <summary>Appends a checkpoint delta.</summary>
        public Task AppendAsync(MigrationCheckpoint checkpoint, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (checkpoint == null) { throw new ArgumentNullException(nameof(checkpoint)); }

            lock (gate)
            {
                string key = Key(checkpoint.PlanHash, checkpoint.SourceFingerprint);
                if (!checkpoints.TryGetValue(key, out StoredCheckpoint? stored))
                {
                    stored = new StoredCheckpoint
                    {
                        PlanHash = checkpoint.PlanHash,
                        SourceFingerprint = checkpoint.SourceFingerprint
                    };
                    checkpoints[key] = stored;
                }

                for (int i = 0; i < checkpoint.Rows.Count; i++)
                {
                    RowResult row = checkpoint.Rows[i];
                    if (stored.Index.TryGetValue(row.SourceId, out int idx))
                    {
                        stored.Rows[idx] = row;
                    }
                    else
                    {
                        stored.Index[row.SourceId] = stored.Rows.Count;
                        stored.Rows.Add(row);
                    }
                }

                stored.LastCommittedSourceId = checkpoint.LastCommittedSourceId;
                stored.PlanHash = checkpoint.PlanHash;
                stored.SourceFingerprint = checkpoint.SourceFingerprint;
            }

            return Task.CompletedTask;
        }

        /// <summary>Loads an incremental checkpoint.</summary>
        public Task<IncrementalCheckpoint?> LoadIncrementalAsync(string planHash, string sourceFingerprint, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(planHash)) { throw new ArgumentException("The plan hash must not be empty.", nameof(planHash)); }
            if (string.IsNullOrWhiteSpace(sourceFingerprint)) { throw new ArgumentException("The source fingerprint must not be empty.", nameof(sourceFingerprint)); }

            lock (gate)
            {
                StoredIncrementalCheckpoint? stored;
                if (!incrementalCheckpoints.TryGetValue(Key(planHash, sourceFingerprint), out stored))
                {
                    return Task.FromResult<IncrementalCheckpoint?>(null);
                }

                return Task.FromResult<IncrementalCheckpoint?>(new IncrementalCheckpoint(stored.PlanHash, stored.SourceFingerprint, stored.Watermark, new Dictionary<string, string>(stored.AppliedVersions, StringComparer.Ordinal)));
            }
        }

        /// <summary>Saves an incremental checkpoint without ever regressing its watermark.</summary>
        public Task SaveIncrementalAsync(IncrementalCheckpoint checkpoint, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (checkpoint == null) { throw new ArgumentNullException(nameof(checkpoint)); }

            lock (gate)
            {
                string key = Key(checkpoint.PlanHash, checkpoint.SourceFingerprint);
                if (!incrementalCheckpoints.TryGetValue(key, out StoredIncrementalCheckpoint? stored))
                {
                    stored = new StoredIncrementalCheckpoint
                    {
                        PlanHash = checkpoint.PlanHash,
                        SourceFingerprint = checkpoint.SourceFingerprint,
                        Watermark = checkpoint.Watermark
                    };
                    foreach (KeyValuePair<string, string> entry in checkpoint.AppliedVersions)
                    {
                        stored.AppliedVersions[entry.Key] = entry.Value;
                    }

                    incrementalCheckpoints[key] = stored;
                    return Task.CompletedTask;
                }

                if (stored.Watermark.CompareTo(checkpoint.Watermark) > 0)
                {
                    return Task.CompletedTask;
                }

                MergeVersions(stored.AppliedVersions, checkpoint.AppliedVersions);
                if (stored.Watermark.CompareTo(checkpoint.Watermark) < 0)
                {
                    stored.Watermark = checkpoint.Watermark;
                }

                stored.PlanHash = checkpoint.PlanHash;
                stored.SourceFingerprint = checkpoint.SourceFingerprint;
            }

            return Task.CompletedTask;
        }

        /// <summary>Loads a backfill checkpoint.</summary>
        public Task<IncrementalBackfillCheckpoint?> LoadBackfillAsync(string backfillHash, string sourceFingerprint, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(backfillHash)) { throw new ArgumentException("The backfill hash must not be empty.", nameof(backfillHash)); }
            if (string.IsNullOrWhiteSpace(sourceFingerprint)) { throw new ArgumentException("The source fingerprint must not be empty.", nameof(sourceFingerprint)); }

            lock (gate)
            {
                StoredBackfillCheckpoint? stored;
                if (!backfillCheckpoints.TryGetValue(Key(backfillHash, sourceFingerprint), out stored))
                {
                    return Task.FromResult<IncrementalBackfillCheckpoint?>(null);
                }

                return Task.FromResult<IncrementalBackfillCheckpoint?>(new IncrementalBackfillCheckpoint(stored.BackfillHash, stored.SourceFingerprint, stored.LastCompletedPartitionEnd, new Dictionary<string, string>(stored.AppliedVersions, StringComparer.Ordinal), stored.Completed, new List<IncrementalBackfillPartitionResult>(stored.CompletedPartitions)));
            }
        }

        /// <summary>Saves a backfill checkpoint without ever moving its partition end backwards.</summary>
        public Task SaveBackfillAsync(IncrementalBackfillCheckpoint checkpoint, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (checkpoint == null) { throw new ArgumentNullException(nameof(checkpoint)); }

            lock (gate)
            {
                string key = Key(checkpoint.BackfillHash, checkpoint.SourceFingerprint);
                if (!backfillCheckpoints.TryGetValue(key, out StoredBackfillCheckpoint? stored))
                {
                    stored = new StoredBackfillCheckpoint
                    {
                        AppliedVersions = new Dictionary<string, string>(checkpoint.AppliedVersions, StringComparer.Ordinal),
                        BackfillHash = checkpoint.BackfillHash,
                        Completed = checkpoint.Completed,
                        CompletedPartitions = new List<IncrementalBackfillPartitionResult>(checkpoint.CompletedPartitions),
                        LastCompletedPartitionEnd = checkpoint.LastCompletedPartitionEnd,
                        SourceFingerprint = checkpoint.SourceFingerprint
                    };
                    backfillCheckpoints[key] = stored;
                    return Task.CompletedTask;
                }

                if (stored.LastCompletedPartitionEnd.CompareTo(checkpoint.LastCompletedPartitionEnd) > 0)
                {
                    return Task.CompletedTask;
                }

                MergeVersions(stored.AppliedVersions, checkpoint.AppliedVersions);
                stored.CompletedPartitions = MergePartitions(stored.CompletedPartitions, checkpoint.CompletedPartitions);
                if (stored.LastCompletedPartitionEnd.CompareTo(checkpoint.LastCompletedPartitionEnd) < 0)
                {
                    stored.LastCompletedPartitionEnd = checkpoint.LastCompletedPartitionEnd;
                }

                stored.Completed = stored.Completed || checkpoint.Completed;
                stored.BackfillHash = checkpoint.BackfillHash;
                stored.SourceFingerprint = checkpoint.SourceFingerprint;
            }

            return Task.CompletedTask;
        }

        /// <summary>Merges applied versions, keeping the greater cursor for each source id.</summary>
        private static void MergeVersions(Dictionary<string, string> target, IReadOnlyDictionary<string, string> source)
        {
            foreach (KeyValuePair<string, string> entry in source.Where(entry => !target.ContainsKey(entry.Key) || IncrementalCursor.Parse(target[entry.Key]).CompareTo(IncrementalCursor.Parse(entry.Value)) < 0))
            {
                target[entry.Key] = entry.Value;
            }
        }

        /// <summary>Merges completed partitions, keeping the checkpoint partition for each index.</summary>
        private static List<IncrementalBackfillPartitionResult> MergePartitions(IReadOnlyList<IncrementalBackfillPartitionResult> stored, IReadOnlyList<IncrementalBackfillPartitionResult> incoming)
        {
            return incoming
                .Concat(stored.Where(partition => incoming.All(candidate => candidate.PartitionIndex != partition.PartitionIndex)))
                .OrderBy(partition => partition.PartitionIndex)
                .ToList();
        }

        private static string Key(string planHash, string sourceFingerprint)
        {
            return planHash + "|" + sourceFingerprint;
        }
    }
}