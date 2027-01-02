// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;

namespace AnointedAutomation.ETL.Cli
{
    /// <summary>The outcome of applying one source record to the target.</summary>
    internal enum ApplyOutcome
    {
        /// <summary>The record was written to the target.</summary>
        Written = 0,
        /// <summary>The record was skipped because its key already exists.</summary>
        Skipped = 1,
        /// <summary>The record has no usable target key.</summary>
        Rejected = 2,
    }
}
