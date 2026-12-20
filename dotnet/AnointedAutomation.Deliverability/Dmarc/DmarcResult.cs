// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Deliverability.Dmarc
{
    /// <summary>
    /// The policy a DMARC record asks receivers to apply to mail that fails both SPF and DKIM alignment.
    /// <see cref="None"/> is the undetermined value (the enum convention for value 0) and is reported only when DNS
    /// gave no usable answer; <see cref="Missing"/> means the domain publishes no usable record, and
    /// <see cref="NoneMonitor"/> is the published <c>p=none</c>, which monitors without blocking.
    /// </summary>
    public enum DmarcPolicy
    {
        /// <summary>Not determined: DNS timed out or failed, so the check knows no policy.</summary>
        None = 0,

        /// <summary>The domain publishes no usable DMARC record.</summary>
        Missing = 1,

        /// <summary><c>p=none</c>: receivers report but take no action.</summary>
        NoneMonitor = 2,

        /// <summary><c>p=quarantine</c>: receivers may treat a failed message as spam.</summary>
        Quarantine = 3,

        /// <summary><c>p=reject</c>: receivers reject a failed message outright.</summary>
        Reject = 4
    }

    /// <summary>
    /// Where the DMARC record that decided the policy was read. <see cref="None"/> is the undetermined value (the enum
    /// convention for value 0) and is reported when no record was used.
    /// </summary>
    public enum DmarcRecordSource
    {
        /// <summary>No record was used.</summary>
        None = 0,

        /// <summary>The record sits at <c>_dmarc.&lt;domain&gt;</c>.</summary>
        Domain = 1,

        /// <summary>The record sits at <c>_dmarc.&lt;organizationalDomain&gt;</c> and covers the subdomain.</summary>
        Organizational = 2
    }

    /// <summary>
    /// What <see cref="DmarcChecker"/> found: the record it used, where it came from, the effective policy the
    /// readiness score reads, the published <c>pct</c>, <c>adkim</c> and <c>aspf</c> values, the aggregate and forensic
    /// report URIs and the typed findings. Every list is a read-only copy, so the answer never changes after the check
    /// returns.
    /// </summary>
    public sealed class DmarcResult
    {
        private readonly IReadOnlyList<DeliverabilityFinding> _findings;
        private readonly IReadOnlyList<string> _rua;
        private readonly IReadOnlyList<string> _ruf;

        /// <summary>Creates a result. The check is the only caller, so the constructor stays internal.</summary>
        /// <param name="domain">The domain that was checked.</param>
        /// <param name="record">The DMARC record that was used, or null when none was.</param>
        /// <param name="source">Where the record was read.</param>
        /// <param name="effectivePolicy">The policy that applies to the checked domain.</param>
        /// <param name="pct">The published <c>pct</c> value, or null when the record has none.</param>
        /// <param name="adkim">The published <c>adkim</c> value, <c>r</c> or <c>s</c>, or null when absent.</param>
        /// <param name="aspf">The published <c>aspf</c> value, <c>r</c> or <c>s</c>, or null when absent.</param>
        /// <param name="rua">The aggregate report URIs, in record order.</param>
        /// <param name="ruf">The forensic report URIs, in record order.</param>
        /// <param name="findings">The findings, sorted by severity descending, then code and evidence.</param>
        /// <exception cref="ArgumentNullException"><paramref name="domain"/> or a list is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="pct"/> is outside 0 to 100.</exception>
        /// <exception cref="ArgumentException"><paramref name="adkim"/> or <paramref name="aspf"/> is not r or s.</exception>
        internal DmarcResult(
            string domain,
            string? record,
            DmarcRecordSource source,
            DmarcPolicy effectivePolicy,
            int? pct,
            char? adkim,
            char? aspf,
            IReadOnlyList<string> rua,
            IReadOnlyList<string> ruf,
            IReadOnlyList<DeliverabilityFinding> findings)
        {
            if (domain == null)
            {
                throw new ArgumentNullException(nameof(domain));
            }
            if (rua == null)
            {
                throw new ArgumentNullException(nameof(rua));
            }
            if (ruf == null)
            {
                throw new ArgumentNullException(nameof(ruf));
            }
            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }
            if (pct.HasValue && (pct.Value < 0 || pct.Value > 100))
            {
                throw new ArgumentOutOfRangeException(nameof(pct), "A DMARC percentage must be 0 to 100.");
            }
            if (adkim.HasValue && adkim.Value != 'r' && adkim.Value != 's')
            {
                throw new ArgumentException("A DMARC adkim value is r or s.", nameof(adkim));
            }
            if (aspf.HasValue && aspf.Value != 'r' && aspf.Value != 's')
            {
                throw new ArgumentException("A DMARC aspf value is r or s.", nameof(aspf));
            }

            Domain = domain;
            Record = record;
            Source = source;
            EffectivePolicy = effectivePolicy;
            Pct = pct;
            Adkim = adkim;
            Aspf = aspf;
            _rua = new List<string>(rua).AsReadOnly();
            _ruf = new List<string>(ruf).AsReadOnly();
            _findings = new List<DeliverabilityFinding>(findings).AsReadOnly();
        }

        /// <summary>The published <c>adkim</c> value, <c>r</c> or <c>s</c>, or null when absent or invalid.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public char? Adkim { get; }

        /// <summary>The published <c>aspf</c> value, <c>r</c> or <c>s</c>, or null when absent or invalid.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public char? Aspf { get; }

        /// <summary>The domain that was checked.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Domain { get; }

        /// <summary>
        /// The policy that applies to the checked domain: <c>p</c> from its own record, or <c>sp</c> (else <c>p</c>)
        /// from the organizational record a subdomain falls back to.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public DmarcPolicy EffectivePolicy { get; }

        /// <summary>The findings, sorted by severity descending, then code and evidence ordinal.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(9)]
        public IReadOnlyList<DeliverabilityFinding> Findings { get { return _findings; } }

        /// <summary>The published <c>pct</c> value, or null when the record has none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public int? Pct { get; }

        /// <summary>The DMARC record that decided the policy, or null when no record was used.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string? Record { get; }

        /// <summary>The aggregate report URIs, in record order, without a <c>!size</c> suffix.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public IReadOnlyList<string> Rua { get { return _rua; } }

        /// <summary>The forensic report URIs, in record order, without a <c>!size</c> suffix.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public IReadOnlyList<string> Ruf { get { return _ruf; } }

        /// <summary>Where the record was read: the domain itself or its organizational domain.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public DmarcRecordSource Source { get; }
    }
}
