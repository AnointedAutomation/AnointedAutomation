// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{
    /// <summary>Reads source records in stable order.</summary>
    public interface ISourceAdapter
    {
        /// <summary>Gets capabilities.</summary>
        ProviderCapabilities Capabilities { get; }

        /// <summary>Gets provider name.</summary>
        string Name { get; }

        /// <summary>Discovers schema.</summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The schema.</returns>
        Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken);

        /// <summary>Returns a stable fingerprint of source content/schema for revalidation.</summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Fingerprint.</returns>
        Task<string> GetFingerprintAsync(CancellationToken cancellationToken);

        /// <summary>Reads records in stable order.</summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Stable-ordered records.</returns>
        IAsyncEnumerable<SourceRecord> ReadAsync(CancellationToken cancellationToken);
    }

    /// <summary>Reads source records in stable order with an explicit cursor window.</summary>
    public interface IIncrementalSourceAdapter : ISourceAdapter
    {
        /// <summary>Gets incremental capabilities.</summary>
        IncrementalSourceCapabilities IncrementalCapabilities { get; }

        /// <summary>Gets the consistent upper bound of the current source snapshot.</summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The inclusive upper bound cursor.</returns>
        Task<IncrementalCursor> GetUpperBoundAsync(CancellationToken cancellationToken);

        /// <summary>Reads records with cursors in (lowerBoundExclusive, upperBoundInclusive].</summary>
        /// <param name="window">Window to read.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Records ordered by ascending cursor.</returns>
        IAsyncEnumerable<IncrementalRecord> ReadWindowAsync(IncrementalWindow window, CancellationToken cancellationToken);
    }

    /// <summary>Writes mapped rows to a target.</summary>
    public interface ITargetAdapter
    {
        /// <summary>Gets capabilities.</summary>
        ProviderCapabilities Capabilities { get; }

        /// <summary>Gets provider name.</summary>
        string Name { get; }

        /// <summary>Discovers schema.</summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The schema.</returns>
        Task<DataSchema> DiscoverSchemaAsync(CancellationToken cancellationToken);

        /// <summary>Checks whether a target key exists (for idempotency/readback).</summary>
        /// <param name="targetKey">Target key.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Existing record when present; otherwise null.</returns>
        Task<JsonObject?> FindByKeyAsync(string targetKey, CancellationToken cancellationToken);

        /// <summary>Writes a row by target key using explicit mode.</summary>
        /// <param name="targetKey">Target key.</param>
        /// <param name="row">Mapped row.</param>
        /// <param name="mode">Apply mode.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Write outcome.</returns>
        Task<WriteReceipt> WriteAsync(string targetKey, JsonObject row, ApplyMode mode, CancellationToken cancellationToken);
    }

    /// <summary>Result of a target write attempt.</summary>
    public sealed class WriteReceipt
    {
        /// <summary>Creates a receipt.</summary>
        /// <param name="status">Status.</param>
        /// <param name="message">Safe message.</param>
        public WriteReceipt(WriteStatus status, string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new System.ArgumentException("The write receipt message must not be empty.", nameof(message));
            }

            Status = status;
            Message = message;
        }

        /// <summary>Gets message.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Message { get; }

        /// <summary>Gets status.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public WriteStatus Status { get; }
    }

    /// <summary>Target write status.</summary>
    public enum WriteStatus
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,
        /// <summary>Write applied.</summary>
        Applied = 1,
        /// <summary>Write skipped because target already has the same key/value as allowed by policy.</summary>
        AlreadyApplied = 2,
        /// <summary>Write failed with known no-apply outcome.</summary>
        Failed = 3,
        /// <summary>Write outcome unknown (timeout/partial response); must reconcile before retry.</summary>
        UnknownOutcome = 4
    }

    /// <summary>Persists checkpoints and row outcomes for resume.</summary>
    public interface ICheckpointStore
    {
        /// <summary>Loads checkpoint for a plan hash/source fingerprint.</summary>
        /// <param name="planHash">Plan hash.</param>
        /// <param name="sourceFingerprint">Source fingerprint.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Checkpoint or null.</returns>
        Task<MigrationCheckpoint?> LoadAsync(string planHash, string sourceFingerprint, CancellationToken cancellationToken);

        /// <summary>Saves checkpoint.</summary>
        /// <param name="checkpoint">Checkpoint.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task SaveAsync(MigrationCheckpoint checkpoint, CancellationToken cancellationToken);

        /// <summary>Appends a checkpoint delta for a batch.</summary>
        /// <param name="checkpoint">Checkpoint delta.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task AppendAsync(MigrationCheckpoint checkpoint, CancellationToken cancellationToken);

        /// <summary>Loads an incremental checkpoint, or null when none exists.</summary>
        /// <param name="planHash">Incremental plan hash.</param>
        /// <param name="sourceFingerprint">Source fingerprint.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Incremental checkpoint or null.</returns>
        Task<IncrementalCheckpoint?> LoadIncrementalAsync(string planHash, string sourceFingerprint, CancellationToken cancellationToken)
        {
            throw new NotSupportedException("This checkpoint store does not implement incremental checkpoints.");
        }

        /// <summary>Saves an incremental checkpoint.</summary>
        /// <param name="checkpoint">Checkpoint.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task SaveIncrementalAsync(IncrementalCheckpoint checkpoint, CancellationToken cancellationToken)
        {
            throw new NotSupportedException("This checkpoint store does not implement incremental checkpoints.");
        }

        /// <summary>Loads a backfill checkpoint, or null when none exists.</summary>
        /// <param name="backfillHash">Backfill plan hash.</param>
        /// <param name="sourceFingerprint">Source fingerprint.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Backfill checkpoint or null.</returns>
        Task<IncrementalBackfillCheckpoint?> LoadBackfillAsync(string backfillHash, string sourceFingerprint, CancellationToken cancellationToken)
        {
            throw new NotSupportedException("This checkpoint store does not implement backfill checkpoints.");
        }

        /// <summary>Saves a backfill checkpoint.</summary>
        /// <param name="checkpoint">Checkpoint.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task SaveBackfillAsync(IncrementalBackfillCheckpoint checkpoint, CancellationToken cancellationToken)
        {
            throw new NotSupportedException("This checkpoint store does not implement backfill checkpoints.");
        }
    }
}
