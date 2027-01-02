// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{

    /// <summary>Target write status.</summary>
    public enum WriteStatus
    {
        /// <summary>Not determined.</summary>
        Unknown = 0,
        /// <summary>Write applied.</summary>
        Applied = 1,
        /// <summary>Write skipped because target already has the same key/value as allowed by policy.</summary>
        AlreadyApplied = 2,
        /// <summary>Write failed with known no-apply outcome.</summary>
        Failed = 3,
        /// <summary>Write outcome unknown (timeout/partial response); must reconcile before retry.</summary>
        UnknownOutcome = 4
    }
}
