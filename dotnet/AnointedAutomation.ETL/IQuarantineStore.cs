// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{
    /// <summary>Persistence contract for per-row rejection envelopes (quarantine).</summary>
    public interface IQuarantineStore
    {
        /// <summary>Stores a rejection envelope for later review and correction.</summary>
        /// <param name="envelope">The rejection envelope to store.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task StoreAsync(RejectionEnvelope envelope, CancellationToken cancellationToken);

        /// <summary>Retrieves a rejection envelope by source id.</summary>
        /// <param name="sourceId">The source id of the row to retrieve.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The rejection envelope, or null if not found.</returns>
        Task<RejectionEnvelope?> RetrieveAsync(string sourceId, CancellationToken cancellationToken);

        /// <summary>Retrieves all rejection envelopes for a given batch/recipe digest.</summary>
        /// <param name="batchDigest">The batch/recipe digest to filter by.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>All matching rejection envelopes.</returns>
        Task<IReadOnlyList<RejectionEnvelope>> RetrieveByBatchDigestAsync(string batchDigest, CancellationToken cancellationToken);

        /// <summary>Purges expired rejection envelopes based on retention policy.</summary>
        /// <param name="retentionDays">Maximum age in days; entries older than this are removed.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task PurgeAsync(int retentionDays, CancellationToken cancellationToken);

        /// <summary>Exports all stored rejection envelopes for operator review.</summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>All stored rejection envelopes.</returns>
        Task<IReadOnlyList<RejectionEnvelope>> ExportAsync(CancellationToken cancellationToken);
    }
}