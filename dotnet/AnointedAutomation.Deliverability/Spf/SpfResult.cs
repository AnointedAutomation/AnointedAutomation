// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Deliverability.Spf
{
    /// <summary>
    /// What <see cref="SpfChecker"/> found: the record it read, the RFC 7208 lookup and void counts, the path those
    /// lookups took, the flattened authorized ranges and the typed findings. Every list is a read-only copy, so the
    /// answer never changes after the check returns.
    /// </summary>
    public sealed class SpfResult
    {
        private readonly IReadOnlyList<string> _authorizedRanges;
        private readonly IReadOnlyList<DeliverabilityFinding> _findings;
        private readonly IReadOnlyList<string> _lookupPath;

        /// <summary>Creates a result. The check is the only caller, so the constructor stays internal.</summary>
        /// <param name="domain">The domain that was checked.</param>
        /// <param name="record">The SPF record that was read, or null when the domain has none or several.</param>
        /// <param name="lookupCount">How many RFC 7208 lookups the tree needs.</param>
        /// <param name="voidLookupCount">How many of those lookups came back NXDOMAIN or NODATA.</param>
        /// <param name="lookupPath">Each lookup in the order it was counted, for example <c>include:_spf.example.net</c>.</param>
        /// <param name="authorizedRanges">The IPv4 and IPv6 ranges the tree authorizes, sorted and deduplicated.</param>
        /// <param name="findings">The findings, sorted by severity descending, then code and evidence.</param>
        /// <exception cref="ArgumentNullException"><paramref name="domain"/> or a list is null.</exception>
        internal SpfResult(
            string domain,
            string? record,
            int lookupCount,
            int voidLookupCount,
            IReadOnlyList<string> lookupPath,
            IReadOnlyList<string> authorizedRanges,
            IReadOnlyList<DeliverabilityFinding> findings)
        {
            if (domain == null)
            {
                throw new ArgumentNullException(nameof(domain));
            }
            if (lookupPath == null)
            {
                throw new ArgumentNullException(nameof(lookupPath));
            }
            if (authorizedRanges == null)
            {
                throw new ArgumentNullException(nameof(authorizedRanges));
            }
            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }

            Domain = domain;
            Record = record;
            LookupCount = lookupCount;
            VoidLookupCount = voidLookupCount;
            _lookupPath = new List<string>(lookupPath).AsReadOnly();
            _authorizedRanges = new List<string>(authorizedRanges).AsReadOnly();
            _findings = new List<DeliverabilityFinding>(findings).AsReadOnly();
        }

        /// <summary>The IPv4 and IPv6 ranges the tree authorizes, sorted ordinal, deduplicated and capped.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public IReadOnlyList<string> AuthorizedRanges { get { return _authorizedRanges; } }

        /// <summary>The domain that was checked.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Domain { get; }

        /// <summary>The findings, sorted by severity descending, then code and evidence ordinal.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public IReadOnlyList<DeliverabilityFinding> Findings { get { return _findings; } }

        /// <summary>How many RFC 7208 lookups the whole tree needs, <c>include</c>, <c>a</c>, <c>mx</c>, <c>ptr</c>, <c>exists</c> and <c>redirect</c> each counted once.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int LookupCount { get; }

        /// <summary>Each lookup in the order it was counted, for example <c>include:_spf.example.net</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<string> LookupPath { get { return _lookupPath; } }

        /// <summary>The SPF record that was read, or null when the domain has none or several.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? Record { get; }

        /// <summary>How many of those lookups came back NXDOMAIN or NODATA.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int VoidLookupCount { get; }
    }
}
