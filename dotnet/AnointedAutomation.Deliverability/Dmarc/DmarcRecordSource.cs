// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Deliverability.Dmarc
{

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
}
