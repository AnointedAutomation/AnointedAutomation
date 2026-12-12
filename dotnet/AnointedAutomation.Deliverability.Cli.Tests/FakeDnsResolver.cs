// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Deliverability.Dns;

namespace AnointedAutomation.Deliverability.Cli.Tests
{
    /// <summary>
    /// An <see cref="IDnsResolver"/> that answers from a table, so the CLI tests never touch DNS. Names are matched after
    /// trimming one trailing dot, ignoring case; a name with no answer set returns <see cref="DnsStatus.NxDomain"/>.
    /// </summary>
    internal sealed class FakeDnsResolver : IDnsResolver
    {
        private readonly Dictionary<string, DnsResult> _answers = new Dictionary<string, DnsResult>(StringComparer.Ordinal);

        /// <summary>Sets the answer for one query type and name.</summary>
        /// <param name="type">The record type: <c>TXT</c>, <c>A</c>, <c>AAAA</c>, <c>MX</c>, <c>PTR</c> or <c>CNAME</c>.</param>
        /// <param name="name">The name or address queried, with or without one trailing dot.</param>
        /// <param name="result">The answer to return.</param>
        internal void Set(string type, string name, DnsResult result)
        {
            _answers[Key(type, name)] = result;
        }

        /// <inheritdoc />
        public Task<DnsResult> QueryTxtAsync(string name, CancellationToken ct = default)
        {
            return Task.FromResult(Answer("TXT", name));
        }

        /// <inheritdoc />
        public Task<DnsResult> QueryAAsync(string name, CancellationToken ct = default)
        {
            return Task.FromResult(Answer("A", name));
        }

        /// <inheritdoc />
        public Task<DnsResult> QueryAaaaAsync(string name, CancellationToken ct = default)
        {
            return Task.FromResult(Answer("AAAA", name));
        }

        /// <inheritdoc />
        public Task<DnsResult> QueryMxAsync(string name, CancellationToken ct = default)
        {
            return Task.FromResult(Answer("MX", name));
        }

        /// <inheritdoc />
        public Task<DnsResult> QueryPtrAsync(string ipAddress, CancellationToken ct = default)
        {
            return Task.FromResult(Answer("PTR", ipAddress));
        }

        /// <inheritdoc />
        public Task<DnsResult> QueryCnameAsync(string name, CancellationToken ct = default)
        {
            return Task.FromResult(Answer("CNAME", name));
        }

        private DnsResult Answer(string type, string name)
        {
            DnsResult? answer;
            if (_answers.TryGetValue(Key(type, name), out answer) && answer != null)
            {
                return answer;
            }
            return new DnsResult(DnsStatus.NxDomain, Array.Empty<string>());
        }

        private static string Key(string type, string name)
        {
            string trimmed = name.EndsWith(".", StringComparison.Ordinal) ? name.Substring(0, name.Length - 1) : name;
            return type.ToUpperInvariant() + "|" + trimmed.ToLowerInvariant();
        }
    }
}
