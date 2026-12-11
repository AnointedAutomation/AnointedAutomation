// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>
    /// An <see cref="IDnsResolver"/> that answers from a table, so a test never touches DNS. Names are matched after
    /// trimming one trailing dot, ignoring case; a name with no answer set returns <see cref="DnsStatus.NxDomain"/>
    /// rather than inventing records. Every query is counted, so a test can prove a check did not repeat a lookup.
    /// </summary>
    internal sealed class FakeDnsResolver : IDnsResolver
    {
        private readonly Dictionary<string, DnsResult> _answers = new Dictionary<string, DnsResult>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _queries = new Dictionary<string, int>(StringComparer.Ordinal);

        /// <summary>Sets the answer for one query type and name.</summary>
        /// <param name="type">The record type: <c>TXT</c>, <c>A</c>, <c>AAAA</c>, <c>MX</c>, <c>PTR</c> or <c>CNAME</c>.</param>
        /// <param name="name">The name or address queried, with or without one trailing dot.</param>
        /// <param name="result">The answer to return.</param>
        /// <exception cref="ArgumentException">The type or name is missing.</exception>
        /// <exception cref="ArgumentNullException"><paramref name="result"/> is null.</exception>
        public void Set(string type, string name, DnsResult result)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }
            _answers[Key(type, name)] = result;
        }

        /// <summary>Counts the queries made for one type and name.</summary>
        /// <param name="type">The record type.</param>
        /// <param name="name">The name or address queried.</param>
        /// <returns>The number of queries, 0 when the pair was never queried.</returns>
        public int QueryCount(string type, string name)
        {
            int count;
            if (!_queries.TryGetValue(Key(type, name), out count))
            {
                return 0;
            }
            return count;
        }

        /// <summary>Reads the TXT answer at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer set with <see cref="Set"/>, or NxDomain.</returns>
        public Task<DnsResult> QueryTxtAsync(string name, CancellationToken ct = default)
        {
            return Task.FromResult(Answer("TXT", name));
        }

        /// <summary>Reads the A answer at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer set with <see cref="Set"/>, or NxDomain.</returns>
        public Task<DnsResult> QueryAAsync(string name, CancellationToken ct = default)
        {
            return Task.FromResult(Answer("A", name));
        }

        /// <summary>Reads the AAAA answer at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer set with <see cref="Set"/>, or NxDomain.</returns>
        public Task<DnsResult> QueryAaaaAsync(string name, CancellationToken ct = default)
        {
            return Task.FromResult(Answer("AAAA", name));
        }

        /// <summary>Reads the MX answer at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer set with <see cref="Set"/>, or NxDomain.</returns>
        public Task<DnsResult> QueryMxAsync(string name, CancellationToken ct = default)
        {
            return Task.FromResult(Answer("MX", name));
        }

        /// <summary>Reads the PTR answer for an address.</summary>
        /// <param name="ipAddress">The address to reverse.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer set with <see cref="Set"/>, or NxDomain.</returns>
        public Task<DnsResult> QueryPtrAsync(string ipAddress, CancellationToken ct = default)
        {
            return Task.FromResult(Answer("PTR", ipAddress));
        }

        /// <summary>Reads the CNAME answer at a name.</summary>
        /// <param name="name">The absolute DNS name.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The answer set with <see cref="Set"/>, or NxDomain.</returns>
        public Task<DnsResult> QueryCnameAsync(string name, CancellationToken ct = default)
        {
            return Task.FromResult(Answer("CNAME", name));
        }

        private DnsResult Answer(string type, string name)
        {
            string key = Key(type, name);

            int count;
            if (!_queries.TryGetValue(key, out count))
            {
                count = 0;
            }
            _queries[key] = count + 1;

            DnsResult? answer;
            if (_answers.TryGetValue(key, out answer) && answer != null)
            {
                return answer;
            }
            return new DnsResult(DnsStatus.NxDomain, Array.Empty<string>());
        }

        private static string Key(string type, string name)
        {
            if (string.IsNullOrWhiteSpace(type))
            {
                throw new ArgumentException("A DNS query needs a record type.", nameof(type));
            }
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A DNS query needs a name.", nameof(name));
            }

            string trimmed = name;
            if (trimmed.EndsWith(".", StringComparison.Ordinal))
            {
                trimmed = trimmed.Substring(0, trimmed.Length - 1);
            }
            return type.ToUpperInvariant() + "|" + trimmed.ToLowerInvariant();
        }
    }
}
