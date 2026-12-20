// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.Deliverability.Dkim;
using AnointedAutomation.Deliverability.Dmarc;
using AnointedAutomation.Deliverability.Ptr;
using AnointedAutomation.Deliverability.Spf;
using AnointedAutomation.Deliverability.Unsubscribe;

namespace AnointedAutomation.Deliverability.Readiness
{
    /// <summary>
    /// The check results the score reads. SPF, DKIM and DMARC are required because every sender needs them; the
    /// unsubscribe and PTR results are optional, and null means the caller did not run that check, which makes its
    /// requirement <see cref="RequirementStatus.NotAssessed"/> rather than a pass.
    /// </summary>
    public sealed class ReadinessInput
    {
        private readonly PtrResult? _ptr;
        private readonly UnsubscribeResult? _unsubscribe;

        /// <summary>Creates an input without the optional checks, which then count as not assessed.</summary>
        /// <param name="spf">The SPF result.</param>
        /// <param name="dkim">The DKIM result.</param>
        /// <param name="dmarc">The DMARC result.</param>
        /// <exception cref="ArgumentNullException">A required result is null.</exception>
        public ReadinessInput(SpfResult spf, DkimResult dkim, DmarcResult dmarc)
            : this(spf, dkim, dmarc, null, null)
        {
        }

        /// <summary>Creates an input with every check result.</summary>
        /// <param name="spf">The SPF result.</param>
        /// <param name="dkim">The DKIM result.</param>
        /// <param name="dmarc">The DMARC result.</param>
        /// <param name="unsubscribe">The unsubscribe header result, or null when the header was not checked.</param>
        /// <param name="ptr">The reverse DNS result, or null when no sending address was checked.</param>
        /// <exception cref="ArgumentNullException">A required result is null.</exception>
        public ReadinessInput(SpfResult spf, DkimResult dkim, DmarcResult dmarc, UnsubscribeResult? unsubscribe, PtrResult? ptr)
        {
            if (spf == null)
            {
                throw new ArgumentNullException(nameof(spf));
            }
            if (dkim == null)
            {
                throw new ArgumentNullException(nameof(dkim));
            }
            if (dmarc == null)
            {
                throw new ArgumentNullException(nameof(dmarc));
            }

            Spf = spf;
            Dkim = dkim;
            Dmarc = dmarc;
            _unsubscribe = unsubscribe;
            _ptr = ptr;
        }

        /// <summary>The DKIM result.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public DkimResult Dkim { get; }

        /// <summary>The DMARC result.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public DmarcResult Dmarc { get; }

        /// <summary>The reverse DNS result, or null when no sending address was checked.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public PtrResult? Ptr { get { return _ptr; } }

        /// <summary>The SPF result.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public SpfResult Spf { get; }

        /// <summary>The unsubscribe header result, or null when the header was not checked.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public UnsubscribeResult? Unsubscribe { get { return _unsubscribe; } }
    }
}
