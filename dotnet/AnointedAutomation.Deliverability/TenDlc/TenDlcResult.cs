// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Deliverability.TenDlc
{
    /// <summary>
    /// What <see cref="TenDlcPreflight.Check"/> found: whether the draft is ready to submit and the typed findings.
    /// <see cref="ReadyToSubmit"/> is true when no finding is an error, so a warning or an info note never blocks the
    /// submission. <see cref="Findings"/> is a read-only copy sorted by severity descending, then code and evidence
    /// ordinal, so two runs over the same draft produce the same output.
    /// </summary>
    public sealed class TenDlcResult
    {
        private readonly IReadOnlyList<DeliverabilityFinding> _findings;

        /// <summary>Creates a result. The check is the only caller, so the constructor stays internal.</summary>
        /// <param name="findings">The findings, sorted deterministically.</param>
        /// <exception cref="ArgumentNullException"><paramref name="findings"/> is null.</exception>
        internal TenDlcResult(IReadOnlyList<DeliverabilityFinding> findings)
        {
            if (findings == null)
            {
                throw new ArgumentNullException(nameof(findings));
            }

            bool ready = true;
            for (int i = 0; i < findings.Count; i++)
            {
                if (findings[i].Severity == DeliverabilitySeverity.Error)
                {
                    ready = false;
                }
            }

            _findings = new List<DeliverabilityFinding>(findings).AsReadOnly();
            ReadyToSubmit = ready;
        }

        /// <summary>The findings, sorted by severity descending, then code and evidence ordinal.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<DeliverabilityFinding> Findings { get { return _findings; } }

        /// <summary>True when no finding is an error, so the draft can be submitted as it stands.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public bool ReadyToSubmit { get; }
    }
}
