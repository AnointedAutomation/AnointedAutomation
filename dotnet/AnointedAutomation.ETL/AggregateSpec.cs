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

    /// <summary>One aggregate output column of a group step, using Reporting aggregate semantics.</summary>
    public sealed class AggregateSpec
    {
        /// <summary>Gets or sets the output field name.</summary>
        public string OutputField { get; set; } = string.Empty;

        /// <summary>Gets or sets the aggregate kind.</summary>
        public TransformationAggregateKind Kind { get; set; } = TransformationAggregateKind.Count;

        /// <summary>Gets or sets the source field; null only for a row count (<see cref="TransformationAggregateKind.Count"/>).</summary>
        public string? SourceField { get; set; }
    }
}
