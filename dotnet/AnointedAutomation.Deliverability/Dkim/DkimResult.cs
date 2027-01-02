// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Deliverability.Dkim
{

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
