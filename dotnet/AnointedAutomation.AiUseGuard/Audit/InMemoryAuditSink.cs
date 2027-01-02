// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.AiUseGuard.Audit
{
    /// <summary>
    /// Keeps the audit entries in memory, so a test or a short-lived call can read them back and a host can hand them to
    /// its own store. It holds entries only, never a value, so keeping it in memory cannot leak what the guard removed.
    /// </summary>
    public sealed class InMemoryAuditSink : IRedactionAuditSink
    {
        private readonly List<AuditEntry> _entries = new List<AuditEntry>();
        private readonly System.Threading.Lock _gate = new System.Threading.Lock();

        /// <summary>A copy of every entry written so far, in the order it arrived.</summary>
        public IReadOnlyList<AuditEntry> Entries
        {
            get
            {
                lock (_gate)
                {
                    return new List<AuditEntry>(_entries).AsReadOnly();
                }
            }
        }

        /// <summary>Writes one entry by adding it to the list.</summary>
        /// <param name="entry">The entry to add. Not null.</param>
        /// <param name="ct">Not used; an in-memory write cannot wait.</param>
        /// <returns>A completed task.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="entry"/> is null.</exception>
        public Task WriteAsync(AuditEntry entry, CancellationToken ct)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            lock (_gate)
            {
                _entries.Add(entry);
            }

            return Task.CompletedTask;
        }
    }
}
