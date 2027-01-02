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

    /// <summary>One pivot value mapped to an output field name.</summary>
    public sealed class PivotColumnSpec
    {
        /// <summary>Gets or sets the pivot field value to match, as invariant scalar text.</summary>
        public string Value { get; set; } = string.Empty;

        /// <summary>Gets or sets the output field name.</summary>
        public string TargetField { get; set; } = string.Empty;
    }
}
