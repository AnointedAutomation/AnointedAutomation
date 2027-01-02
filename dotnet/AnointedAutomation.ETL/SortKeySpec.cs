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

    /// <summary>One stable sort key.</summary>
    public sealed class SortKeySpec
    {
        /// <summary>Gets or sets the field name.</summary>
        public string Field { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the key sorts ascending.</summary>
        public bool Ascending { get; set; } = true;
    }
}
