// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{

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
}
