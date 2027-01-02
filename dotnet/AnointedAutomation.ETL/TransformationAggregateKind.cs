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

    /// <summary>The aggregate a GroupAggregate step computes over its group's rows, matching Reporting semantics.</summary>
    public enum TransformationAggregateKind
    {
        /// <summary>The aggregate kind was not specified.</summary>
        Unknown = 0,
        /// <summary>Counts rows, or non-null values of a field.</summary>
        Count = 1,
        /// <summary>Sums decimal values.</summary>
        Sum = 2,
        /// <summary>Finds the minimum decimal value.</summary>
        Min = 3,
        /// <summary>Finds the maximum decimal value.</summary>
        Max = 4,
        /// <summary>Averages decimal values: sum divided by non-null count.</summary>
        Average = 5
    }
}
