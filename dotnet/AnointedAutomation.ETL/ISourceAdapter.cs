// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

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
}
