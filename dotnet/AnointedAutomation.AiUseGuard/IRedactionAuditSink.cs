// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// One place the audit entries go: an in-memory list, a JSON Lines file, the application log, a durable store. A
    /// sink receives entries that hold a hash and never the value itself, so it cannot leak what the guard removed.
    /// </summary>
    public interface IRedactionAuditSink
    {
        /// <summary>Writes one audit entry.</summary>
        /// <param name="entry">The entry to write. Not null.</param>
        /// <param name="ct">Cancels the write.</param>
        /// <returns>A task that completes when the entry has been written.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="entry"/> is null.</exception>
        Task WriteAsync(AuditEntry entry, CancellationToken ct);
    }
}
