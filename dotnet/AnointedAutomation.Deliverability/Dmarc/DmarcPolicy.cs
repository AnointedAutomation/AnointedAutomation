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
}
