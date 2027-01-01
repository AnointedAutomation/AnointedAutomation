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
    /// <summary>How an incremental run observes the source.</summary>
    public enum IncrementalChangeDataCaptureMode
    {
        /// <summary>The mode was not determined.</summary>
        Unknown = 0,
        /// <summary>The source is polled in overlapping windows; it cannot claim complete change data capture.</summary>
        PollingOnly = 1,
        /// <summary>The source exposes change data capture natively.</summary>
        ChangeDataCapture = 2
    }

}
