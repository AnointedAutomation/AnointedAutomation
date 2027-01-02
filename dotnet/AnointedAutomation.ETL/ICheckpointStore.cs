// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{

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
    }
}
