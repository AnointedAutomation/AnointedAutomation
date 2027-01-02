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
    /// <summary>The transformation a recipe step performs.</summary>
    public enum TransformationStepKind
    {
        /// <summary>The step kind was not specified.</summary>
        Unknown = 0,
        /// <summary>Keep only the declared fields, in the declared order.</summary>
        Select = 1,
        /// <summary>Rename fields without changing their values.</summary>
        Rename = 2,
        /// <summary>Remove the declared fields.</summary>
        Drop = 3,
        /// <summary>Keep rows whose typed rule condition is true.</summary>
        Filter = 4,
        /// <summary>Explicitly cast one field to another declared type with an explicit decimal scale.</summary>
        Cast = 5,
        /// <summary>Fill a missing or null field with an explicit default value.</summary>
        Default = 6,
        /// <summary>Trim, collapse whitespace or change case of a text field.</summary>
        Normalize = 7,
        /// <summary>Split one text field into declared target fields.</summary>
        Split = 8,
        /// <summary>Join several fields into one target field.</summary>
        Concatenate = 9,
        /// <summary>Append rows from another named table.</summary>
        Union = 10,
        /// <summary>Join rows with another named table by key.</summary>
        Lookup = 11,
        /// <summary>Remove duplicate rows by the declared key fields, keeping the first.</summary>
        Distinct = 12,
        /// <summary>Group rows and compute aggregates with Reporting semantics (count, sum, min, max, average).</summary>
        GroupAggregate = 13,
        /// <summary>Turn row values of one field into declared columns.</summary>
        Pivot = 14,
        /// <summary>Turn declared columns into name/value row pairs.</summary>
        Unpivot = 15,
        /// <summary>Stable sort by declared key fields.</summary>
        Sort = 16
    }
}
