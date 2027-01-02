// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using AnointedAutomation.RulesEngine;

namespace AnointedAutomation.ETL
{

    /// <summary>How concatenation treats a missing or null source value.</summary>
    public enum ConcatenateNullHandling
    {
        /// <summary>The handling was not specified.</summary>
        Unknown = 0,
        /// <summary>Fail the row with a clear error.</summary>
        Fail = 1,
        /// <summary>Treat a missing or null value as an empty string.</summary>
        TreatAsEmpty = 2
    }
}
