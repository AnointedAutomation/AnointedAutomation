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

    /// <summary>A declarative rule condition that compiles to an AnointedAutomation.RulesEngine expression.</summary>
    public sealed class ConditionSpec
    {
        /// <summary>Gets or sets the node kind.</summary>
        public ConditionNodeKind Kind { get; set; }

        /// <summary>Gets or sets the fact field for a comparison or null check.</summary>
        public string? FactField { get; set; }

        /// <summary>Gets or sets the comparison operator.</summary>
        public ComparisonOperator? Operator { get; set; }

        /// <summary>Gets or sets the comparison value as a JSON scalar.</summary>
        public JsonNode? Value { get; set; }

        /// <summary>Gets or sets the child conditions of All, Any or Not.</summary>
        public List<ConditionSpec>? Children { get; set; }
    }
}
