// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace AnointedAutomation.ETL
{
    /// <summary>The cursor policy a source advertises for incremental extraction.</summary>
    public enum IncrementalCursorKind
    {
        /// <summary>The cursor policy was not determined.</summary>
        Unknown = 0,
        /// <summary>A monotonic change sequence that never moves backwards.</summary>
        MonotonicSequence = 1,
        /// <summary>A UTC timestamp plus a unique tie-breaker key, ordered by the tuple.</summary>
        TimestampUniqueKey = 2
    }

}
