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

    /// <summary>One field rename pair.</summary>
    public sealed class FieldRename
    {
        /// <summary>Gets or sets the current field name.</summary>
        public string From { get; set; } = string.Empty;

        /// <summary>Gets or sets the new field name.</summary>
        public string To { get; set; } = string.Empty;
    }
}
