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

        /// <summary>Aborts the target, rolling back any partial writes where possible.</summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task AbortAsync(CancellationToken cancellationToken);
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

        /// <summary>
        /// Appends a checkpoint delta for a batch. The checkpoint carries the plan hash, source fingerprint, last
        /// committed source id and the batch's committed row outcomes; implementations merge the rows into the
        /// stored checkpoint without replacing earlier rows. The append is atomic per batch: a failure or
        /// cancellation must leave the previously persisted checkpoint unchanged. When
        /// <paramref name="cancellationToken"/> is canceled, the method must throw
        /// <see cref="OperationCanceledException"/> and must not commit the delta.
        /// </summary>
        /// <param name="checkpoint">Checkpoint delta containing the committed rows and last committed source id for the batch.</param>
        /// <param name="cancellationToken">Token that cancels the append.</param>
        /// <returns>A task that completes when the delta is durably appended.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="checkpoint"/> is null.</exception>
        /// <exception cref="OperationCanceledException">The operation was canceled before the delta was appended.</exception>
        Task AppendAsync(MigrationCheckpoint checkpoint, CancellationToken cancellationToken);
    }
}
