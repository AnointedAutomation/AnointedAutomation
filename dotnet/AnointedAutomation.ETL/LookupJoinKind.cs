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

    /// <summary>How a lookup join treats rows without a match on the other side.</summary>
    public enum LookupJoinKind
    {
        /// <summary>The join kind was not specified.</summary>
        Unknown = 0,
        /// <summary>Keep only matched rows.</summary>
        Inner = 1,
        /// <summary>Keep every left row and matched right fields; unmatched left rows are kept without right fields.</summary>
        Left = 2,
        /// <summary>Keep every left row and every unmatched right row.</summary>
        Full = 3
    }
}
