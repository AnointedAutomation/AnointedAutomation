// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL
{
    /// <summary>Durable, file-based checkpoint store for resumable migration runs.</summary>
    /// <remarks>Checkpoints survive process restarts because they are written to disk atomically
    /// (temp file then replace) and keyed by a hash of the plan hash and source fingerprint, so
    /// file names are safe on every file system. The temp file is flushed to disk before the move
    /// and uses a unique name so concurrent processes sharing the root do not collide. A single
    /// writer per plan hash/source fingerprint key is required; the in-process lock serializes
    /// callers within one process, but cross-process single-writer is a deployment concern.</remarks>
    public sealed class JsonFileCheckpointStore : ICheckpointStore
    {
        private readonly System.Threading.Lock gate = new();
        private readonly string rootPath;

        /// <summary>Creates a file-based checkpoint store.</summary>
        /// <param name="rootPath">Directory that holds checkpoint files. It is created when missing.</param>
        public JsonFileCheckpointStore(string rootPath)
        {
            if (string.IsNullOrWhiteSpace(rootPath))
            {
                throw new ArgumentException("The checkpoint root path must not be empty.", nameof(rootPath));
            }

            this.rootPath = rootPath;
            Directory.CreateDirectory(rootPath);
        }

        /// <summary>Loads checkpoint for a plan hash/source fingerprint.</summary>
        public Task<MigrationCheckpoint?> LoadAsync(string planHash, string sourceFingerprint, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(planHash))
            {
                throw new ArgumentException("The plan hash must not be empty.", nameof(planHash));
            }

            if (string.IsNullOrWhiteSpace(sourceFingerprint))
            {
                throw new ArgumentException("The source fingerprint must not be empty.", nameof(sourceFingerprint));
            }

            lock (gate)
            {
                string path = PathFor(planHash, sourceFingerprint);
                if (!File.Exists(path))
                {
                    return Task.FromResult<MigrationCheckpoint?>(null);
                }

                string json = File.ReadAllText(path);
                MigrationCheckpoint? checkpoint = DeserializeCheckpoint(json, path, planHash);
                return Task.FromResult<MigrationCheckpoint?>(checkpoint);
            }
        }

        /// <summary>Saves checkpoint, replacing any existing file for the same key.</summary>
        public Task SaveAsync(MigrationCheckpoint checkpoint, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (checkpoint == null)
            {
                throw new ArgumentNullException(nameof(checkpoint));
            }

            lock (gate)
            {
                string path = PathFor(checkpoint.PlanHash, checkpoint.SourceFingerprint);
                WriteAtomic(path, checkpoint);
            }

            return Task.CompletedTask;
        }

        /// <summary>Appends a checkpoint delta: rows are merged by source id and the file is rewritten atomically.</summary>
        public Task AppendAsync(MigrationCheckpoint checkpoint, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (checkpoint == null)
            {
                throw new ArgumentNullException(nameof(checkpoint));
            }

            lock (gate)
            {
                string path = PathFor(checkpoint.PlanHash, checkpoint.SourceFingerprint);
                MigrationCheckpoint? existing = null;
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    existing = DeserializeCheckpoint(json, path, checkpoint.PlanHash);
                }

                MigrationCheckpoint merged = Merge(existing, checkpoint);
                WriteAtomic(path, merged);
            }

            return Task.CompletedTask;
        }

        private static MigrationCheckpoint Merge(MigrationCheckpoint? existing, MigrationCheckpoint delta)
        {
            Dictionary<string, RowResult> rows = new Dictionary<string, RowResult>(StringComparer.Ordinal);
            string lastCommitted = delta.LastCommittedSourceId;
            if (existing != null)
            {
                if (string.IsNullOrWhiteSpace(delta.LastCommittedSourceId))
                {
                    lastCommitted = existing.LastCommittedSourceId;
                }

                for (int i = 0; i < existing.Rows.Count; i++)
                {
                    RowResult row = existing.Rows[i];
                    rows[row.SourceId] = row;
                }
            }

            for (int i = 0; i < delta.Rows.Count; i++)
            {
                RowResult row = delta.Rows[i];
                rows[row.SourceId] = row;
            }

            List<RowResult> mergedRows = new List<RowResult>(rows.Count);
            foreach (KeyValuePair<string, RowResult> entry in rows)
            {
                mergedRows.Add(entry.Value);
            }

            return new MigrationCheckpoint(delta.PlanHash, delta.SourceFingerprint, lastCommitted, mergedRows);
        }

        private static MigrationCheckpoint DeserializeCheckpoint(string json, string path, string planHash)
        {
            try
            {
                MigrationCheckpoint? checkpoint = JsonSerializer.Deserialize<MigrationCheckpoint>(json);
                if (checkpoint == null)
                {
                    throw new InvalidOperationException("The checkpoint file '" + path + "' for plan hash '" + planHash + "' is empty or contains no checkpoint data.");
                }

                return checkpoint;
            }
            catch (JsonException ex)
            {
                LogMessage.Warning("Checkpoint store: the checkpoint file '" + path + "' for plan hash '" + planHash + "' is corrupt or truncated and cannot be deserialized.", ex);
                throw new InvalidOperationException("The checkpoint file '" + path + "' for plan hash '" + planHash + "' is corrupt or truncated and cannot be deserialized.", ex);
            }
        }

        private static void WriteAtomic(string path, MigrationCheckpoint checkpoint)
        {
            string tempPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            byte[] bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(checkpoint));
            using (FileStream stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }

            File.Move(tempPath, path, overwrite: true);
        }

        private string PathFor(string planHash, string sourceFingerprint)
        {
            string key = planHash + "|" + sourceFingerprint;
            string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
            return Path.Combine(rootPath, hash + ".json");
        }
    }
}
