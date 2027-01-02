// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{
    /// <summary>An adapter that can report a full schema profile instead of a flat <see cref="DataSchema"/>.</summary>
    public interface ISchemaProfileProvider
    {
        /// <summary>Discovers the full schema profile: objects, keys, indexes, references, constraints and metadata.</summary>
        /// <param name="cancellationToken">Cancellation token; the caller supplies its timeout.</param>
        /// <returns>The discovered profile.</returns>
        Task<SchemaProfile> ProfileSchemaAsync(CancellationToken cancellationToken);
    }
}
