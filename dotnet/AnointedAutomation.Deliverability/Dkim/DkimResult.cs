// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Deliverability.Dkim
{
    /// <summary>
    /// What <see cref="DkimChecker"/> found for one selector: whether a key record exists, its type, the RSA modulus
    /// bit length or the 256-bit ed25519 length, and whether the key is revoked or in test mode. Every property is a
    /// read-only value, so the answer never changes after the check returns.
    /// </summary>
    public sealed class DkimSelectorResult
    {
        /// <summary>Creates a selector result. The check is the only caller, so the constructor stays internal.</summary>
        /// <param name="selector">The selector that was checked, lower case.</param>
        /// <param name="found">True when a key record exists at the selector name.</param>
        /// <param name="keyType">The <c>k=</c> value, <c>rsa</c> when the tag is absent, or null when no key was found.</param>
        /// <param name="keyBits">The key length in bits, or null when it is unknown.</param>
        /// <param name="revoked">True when <c>p=</c> is empty, which revokes the key.</param>
        /// <param name="testMode">True when <c>t=</c> contains <c>y</c>.</param>
        /// <exception cref="ArgumentNullException"><paramref name="selector"/> is null.</exception>
        internal DkimSelectorResult(string selector, bool found, string? keyType, int? keyBits, bool revoked, bool testMode)
        {
            if (selector == null)
            {
                throw new ArgumentNullException(nameof(selector));
            }

            Selector = selector;
            Found = found;
            KeyType = keyType;
            KeyBits = keyBits;
            Revoked = revoked;
            TestMode = testMode;
        }

        /// <summary>True when a key record exists at <c>&lt;selector&gt;._domainkey.&lt;domain&gt;</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool Found { get; }

        /// <summary>The key length in bits, null when no key was found or its length could not be read.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public int? KeyBits { get; }

        /// <summary>The <c>k=</c> value, <c>rsa</c> when the tag is absent, or null when no key was found.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string? KeyType { get; }

        /// <summary>True when <c>p=</c> is empty, which RFC 6376 section 3.6.1 defines as a revoked key.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public bool Revoked { get; }

        /// <summary>The selector that was checked, lower case.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Selector { get; }

        /// <summary>True when <c>t=</c> contains <c>y</c>, the testing flag.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public bool TestMode { get; }
    }

    /// <summary>
    /// What <see cref="DkimChecker"/> found: the domain, one result per selector that was checked, in the order asked,
    /// and the typed findings. Every list is a read-only copy, sorted findings first.
    /// </summary>
    public sealed class DkimResult
    {
        private readonly IReadOnlyList<DeliverabilityFinding> _findings;
        private readonly IReadOnlyList<DkimSelectorResult> _selectors;

        /// <summary>Creates a result. The check is the only caller, so the constructor stays internal.</summary>
        /// <param name="domain">The domain that was checked.</param>
        /// <param name="selectors">One result per selector, in the order checked.</param>
        /// <param name="findings">The findings, sorted by severity descending, then code and evidence.</param>
        /// <exception cref="ArgumentNullException"><paramref name="domain"/> or a list is null.</exception>
        internal DkimResult(string domain, IReadOnlyList<DkimSelectorResult> selectors, IReadOnlyList<DeliverabilityFinding> findings)
        {
            if (domain == null)
            {
                throw new ArgumentNullException(nameof(domain));
            }
            if (selectors == null)
            {
                throw new ArgumentNullException(nameof(selectors));
            }
            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }

            Domain = domain;
            _selectors = new List<DkimSelectorResult>(selectors).AsReadOnly();
            _findings = new List<DeliverabilityFinding>(findings).AsReadOnly();
        }

        /// <summary>The domain that was checked, lower case, without a trailing dot.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Domain { get; }

        /// <summary>The findings, sorted by severity descending, then code and evidence ordinal.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyList<DeliverabilityFinding> Findings { get { return _findings; } }

        /// <summary>One result per selector, in the order checked.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<DkimSelectorResult> Selectors { get { return _selectors; } }
    }
}
