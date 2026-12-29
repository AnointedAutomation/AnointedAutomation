// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{
    /// <summary>Local in-memory quarantine store for rejection envelopes with retention/purge and export policy.</summary>
    public sealed class LocalQuarantineStore : IQuarantineStore
    {
        private sealed class StoredEnvelope
        {
            public RejectionEnvelope? Envelope { get; set; }
            public DateTime StoredAt { get; set; }
        }

        private readonly Dictionary<string, StoredEnvelope> envelopes = new Dictionary<string, StoredEnvelope>(StringComparer.Ordinal);
        private readonly object gate = new object();

        /// <inheritdoc />
        public Task StoreAsync(RejectionEnvelope envelope, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            lock (gate)
            {
                envelopes[envelope.SourceId] = new StoredEnvelope
                {
                    Envelope = envelope,
                    StoredAt = DateTime.UtcNow
                };
            }

            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<RejectionEnvelope?> RetrieveAsync(string sourceId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            lock (gate)
            {
                if (envelopes.TryGetValue(sourceId, out StoredEnvelope? stored))
                {
                    return Task.FromResult<RejectionEnvelope?>(stored.Envelope);
                }

                return Task.FromResult<RejectionEnvelope?>(null);
            }
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<RejectionEnvelope>> RetrieveByBatchDigestAsync(string batchDigest, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            lock (gate)
            {
                var matching = envelopes.Values
                    .Where(e => e.Envelope != null && string.Equals(e.Envelope.BatchDigest, batchDigest, StringComparison.Ordinal))
                    .Select(e => e.Envelope!)
                    .ToList();

                return Task.FromResult<IReadOnlyList<RejectionEnvelope>>(matching);
            }
        }

        /// <inheritdoc />
        public Task PurgeAsync(int retentionDays, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            lock (gate)
            {
                if (retentionDays < 0)
                {
                    return Task.CompletedTask;
                }

                DateTime cutoff = DateTime.UtcNow.AddDays(-retentionDays);
                List<string> toRemove = new List<string>();

                foreach (KeyValuePair<string, StoredEnvelope> entry in envelopes)
                {
                    if (entry.Value.StoredAt < cutoff)
                    {
                        toRemove.Add(entry.Key);
                    }
                }

                foreach (string key in toRemove)
                {
                    envelopes.Remove(key);
                }
            }

            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<RejectionEnvelope>> ExportAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            lock (gate)
            {
                var result = envelopes.Values
                    .Where(e => e.Envelope != null)
                    .Select(e => e.Envelope!)
                    .ToList();

                return Task.FromResult<IReadOnlyList<RejectionEnvelope>>(result);
            }
        }
    }
}