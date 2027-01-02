// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Deliverability.Ptr
{

    /// <summary>
    /// What <see cref="PtrChecker"/> found: one result per sending address, in the order the caller passed them, and
    /// the typed findings. Both lists are read-only copies.
    /// </summary>
    public sealed class PtrResult
    {
        private readonly IReadOnlyList<DeliverabilityFinding> _findings;
        private readonly IReadOnlyList<PtrIpResult> _ips;

        /// <summary>Creates a result. The check is the only caller, so the constructor stays internal.</summary>
        /// <param name="ips">One result per address, in the order checked.</param>
        /// <param name="findings">The findings, sorted by severity descending, then code and evidence.</param>
        /// <exception cref="ArgumentNullException">A list is null.</exception>
        internal PtrResult(IReadOnlyList<PtrIpResult> ips, IReadOnlyList<DeliverabilityFinding> findings)
        {
            if (ips == null)
            {
                throw new ArgumentNullException(nameof(ips));
            }
            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }

            _ips = new List<PtrIpResult>(ips).AsReadOnly();
            _findings = new List<DeliverabilityFinding>(findings).AsReadOnly();
        }

        /// <summary>The findings, sorted by severity descending, then code and evidence ordinal.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<DeliverabilityFinding> Findings { get { return _findings; } }

        /// <summary>One result per sending address, in the order checked.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public IReadOnlyList<PtrIpResult> Ips { get { return _ips; } }
    }
}
