// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Deliverability.Dns
{
    /// <summary>
    /// The outcome of one DNS query. <see cref="None"/> is the undetermined value (the enum convention for value 0) and
    /// a resolver never returns it; the other values are ordinary DNS outcomes, so a check reads them instead of
    /// catching exceptions.
    /// </summary>
    public enum DnsStatus
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary>The name exists and has at least one record of the requested type.</summary>
        Ok = 1,

        /// <summary>The name does not exist (NXDOMAIN, RFC 1035 section 4.1.1).</summary>
        NxDomain = 2,

        /// <summary>The name exists but has no record of the requested type (NODATA).</summary>
        NoData = 3,

        /// <summary>The query timed out before an answer arrived.</summary>
        Timeout = 4,

        /// <summary>The server answered with a failure (SERVFAIL).</summary>
        ServerFail = 5
    }
}
