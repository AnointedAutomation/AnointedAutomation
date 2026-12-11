// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Deliverability.Dns
{
    /// <summary>
    /// Wraps a resolver so an audit never sends the same query twice. Two SPF includes of one domain, or a DKIM alias
    /// read by two checks, cost one lookup; the answer, including a failure status, is reused for the rest of the call.
    /// The cache lives as long as this instance, so a caller that wants a fresh audit creates a new one.
    /// </summary>
    public sealed class CachingDnsResolver : IDnsResolver
    {
        private readonly IDnsResolver _inner;
        private readonly Dictionary<string, Task<DnsResult>> _answers = new Dictionary<string, Task<DnsResult>>(StringComparer.Ordinal);
        private readonly object _lock = new object();

        /// <summary>Creates a cache in front of a resolver.</summary>
        /// <param name="inner">The resolver that does the real lookups.</param>
        /// <exception cref="ArgumentNullException"><paramref name="inner"/> is null.</exception>
        public CachingDnsResolver(IDnsResolver inner)
        {
            if (inner == null)
            {
                throw new ArgumentNullException(nameof(inner));
            }
            _inner = inner;
        }

        /// <summary>Reads the TXT records at a name, once per name for the life of the cache.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query. A cancelled first query is not cached.</param>
        /// <returns>The answer.</returns>
        public Task<DnsResult> QueryTxtAsync(string name, CancellationToken ct = default)
        {
            return Once("TXT", name, token => _inner.QueryTxtAsync(name, token), ct);
        }

        /// <summary>Reads the A records at a name, once per name for the life of the cache.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer.</returns>
        public Task<DnsResult> QueryAAsync(string name, CancellationToken ct = default)
        {
            return Once("A", name, token => _inner.QueryAAsync(name, token), ct);
        }

        /// <summary>Reads the AAAA records at a name, once per name for the life of the cache.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer.</returns>
        public Task<DnsResult> QueryAaaaAsync(string name, CancellationToken ct = default)
        {
            return Once("AAAA", name, token => _inner.QueryAaaaAsync(name, token), ct);
        }

        /// <summary>Reads the MX records at a name, once per name for the life of the cache.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer.</returns>
        public Task<DnsResult> QueryMxAsync(string name, CancellationToken ct = default)
        {
            return Once("MX", name, token => _inner.QueryMxAsync(name, token), ct);
        }

        /// <summary>Reads the PTR records for an address, once per address for the life of the cache.</summary>
        /// <param name="ipAddress">The address to reverse.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer.</returns>
        public Task<DnsResult> QueryPtrAsync(string ipAddress, CancellationToken ct = default)
        {
            return Once("PTR", ipAddress, token => _inner.QueryPtrAsync(ipAddress, token), ct);
        }

        /// <summary>Reads the CNAME record at a name, once per name for the life of the cache.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer.</returns>
        public Task<DnsResult> QueryCnameAsync(string name, CancellationToken ct = default)
        {
            return Once("CNAME", name, token => _inner.QueryCnameAsync(name, token), ct);
        }

        /// <summary>Runs one query once per key, removing a cancelled or failed task so the next call can retry.</summary>
        /// <param name="type">The record type.</param>
        /// <param name="key">The name or address.</param>
        /// <param name="run">The lookup to run.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The shared answer.</returns>
        private Task<DnsResult> Once(string type, string key, Func<CancellationToken, Task<DnsResult>> run, CancellationToken ct)
        {
            string cacheKey = type + "|" + key.Trim().TrimEnd('.').ToLowerInvariant();
            Task<DnsResult>? cached;
            lock (_lock)
            {
                if (_answers.TryGetValue(cacheKey, out cached))
                {
                    return cached;
                }
            }

            Task<DnsResult> answer = run(ct);
            lock (_lock)
            {
                Task<DnsResult>? existing;
                if (_answers.TryGetValue(cacheKey, out existing))
                {
                    return existing;
                }
                _answers[cacheKey] = answer;
            }
            return answer;
        }
    }
}
