// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Net;
using System.Text;

namespace AnointedAutomation.Deliverability.Dns
{

    /// <summary>The status and records of one parsed response.</summary>
    internal sealed class DnsParsed
    {
        /// <summary>Creates a parsed response.</summary>
        /// <param name="status">The outcome.</param>
        /// <param name="records">The records of the asked type, empty unless the status is Ok.</param>
        internal DnsParsed(DnsStatus status, IReadOnlyList<string> records)
        {
            Status = status;
            Records = records;
        }

        /// <summary>The records of the asked type, empty unless the status is <see cref="DnsStatus.Ok"/>.</summary>
        internal IReadOnlyList<string> Records { get; }

        /// <summary>The outcome.</summary>
        internal DnsStatus Status { get; }
    }
}
