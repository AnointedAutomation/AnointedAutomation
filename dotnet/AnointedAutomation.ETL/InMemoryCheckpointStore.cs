// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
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

        private readonly Dictionary<string, StoredCheckpoint> checkpoints = new Dictionary<string, StoredCheckpoint>(StringComparer.Ordinal);
        private readonly System.Threading.Lock gate = new System.Threading.Lock();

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

        private static string Key(string planHash, string sourceFingerprint)
        {
            return planHash + "|" + sourceFingerprint;
        }
    }
}
