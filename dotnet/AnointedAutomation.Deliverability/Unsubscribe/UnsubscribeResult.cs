// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Deliverability.Unsubscribe
{
    /// <summary>
    /// What <see cref="UnsubscribeHeaderChecker"/> found: the URIs the message offers for unsubscribing, whether the
    /// message meets the RFC 8058 one-click rules, and the typed findings. Every list is a read-only copy, so the answer
    /// never changes after the check returns.
    /// </summary>
    public sealed class UnsubscribeResult
    {
        private readonly IReadOnlyList<DeliverabilityFinding> _findings;
        private readonly IReadOnlyList<string> _unsubscribeUris;

        /// <summary>Creates a result. The check is the only caller, so the constructor stays internal.</summary>
        /// <param name="unsubscribeUris">The URIs from every <c>List-Unsubscribe</c> header, in header order.</param>
        /// <param name="oneClickReady">True when the message is marketing mail and has no error finding.</param>
        /// <param name="findings">The findings, sorted by severity descending, then code and evidence.</param>
        /// <exception cref="ArgumentNullException">A list is null.</exception>
        internal UnsubscribeResult(IReadOnlyList<string> unsubscribeUris, bool oneClickReady, IReadOnlyList<DeliverabilityFinding> findings)
        {
            if (unsubscribeUris == null)
            {
                throw new ArgumentNullException(nameof(unsubscribeUris));
            }
            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }

            _unsubscribeUris = new List<string>(unsubscribeUris).AsReadOnly();
            _findings = new List<DeliverabilityFinding>(findings).AsReadOnly();
            OneClickReady = oneClickReady;
        }

        /// <summary>The findings, sorted by severity descending, then code and evidence ordinal.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyList<DeliverabilityFinding> Findings { get { return _findings; } }

        /// <summary>True when the message is marketing mail and has no error finding.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool OneClickReady { get; }

        /// <summary>The URIs from every <c>List-Unsubscribe</c> header, in header order, without the angle brackets.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<string> UnsubscribeUris { get { return _unsubscribeUris; } }
    }
}
