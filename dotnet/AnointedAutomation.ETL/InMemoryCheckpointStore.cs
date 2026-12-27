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
        private readonly Dictionary<string, MigrationCheckpoint> checkpoints = new Dictionary<string, MigrationCheckpoint>(StringComparer.Ordinal);
        private readonly object gate = new object();

        /// <summary>Loads checkpoint.</summary>
        public Task<MigrationCheckpoint?> LoadAsync(string planHash, string sourceFingerprint, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(planHash)) { throw new ArgumentException("The plan hash must not be empty.", nameof(planHash)); }
            if (string.IsNullOrWhiteSpace(sourceFingerprint)) { throw new ArgumentException("The source fingerprint must not be empty.", nameof(sourceFingerprint)); }

            lock (gate)
            {
                MigrationCheckpoint? value;
                checkpoints.TryGetValue(Key(planHash, sourceFingerprint), out value);
                return Task.FromResult(value);
            }
        }

        /// <summary>Saves checkpoint.</summary>
        public Task SaveAsync(MigrationCheckpoint checkpoint, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (checkpoint == null) { throw new ArgumentNullException(nameof(checkpoint)); }

            lock (gate)
            {
                checkpoints[Key(checkpoint.PlanHash, checkpoint.SourceFingerprint)] = checkpoint;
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
                if (!checkpoints.TryGetValue(key, out MigrationCheckpoint? existing))
                {
                    checkpoints[key] = checkpoint;
                    return Task.CompletedTask;
                }

                List<RowResult> merged = new List<RowResult>(existing.Rows.Count + checkpoint.Rows.Count);
                merged.AddRange(existing.Rows);
                merged.AddRange(checkpoint.Rows);
                checkpoints[key] = new MigrationCheckpoint(existing.PlanHash, existing.SourceFingerprint, checkpoint.LastCommittedSourceId, merged);
            }

            return Task.CompletedTask;
        }

        private static string Key(string planHash, string sourceFingerprint)
        {
            return planHash + "|" + sourceFingerprint;
        }
    }
}
