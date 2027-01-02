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

    /// <summary>What a filter does when a comparison cannot be decided because a field is missing, null or of another type.</summary>
    public enum FilterIndeterminatePolicy
    {
        /// <summary>The policy was not specified.</summary>
        Unknown = 0,
        /// <summary>Drop the row and count it as indeterminate.</summary>
        Exclude = 1,
        /// <summary>Keep the row and count it as indeterminate.</summary>
        Include = 2,
        /// <summary>Fail the run with a clear error.</summary>
        Error = 3
    }
}
