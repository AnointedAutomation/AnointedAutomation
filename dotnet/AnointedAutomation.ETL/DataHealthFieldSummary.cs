// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.DataMigration;
using AnointedAutomation.DataQuality;
using AnointedAutomation.Matching;


namespace AnointedAutomation.ETL
{

    /// <summary>One field's sampled shape in the machine-readable health summary.</summary>
    public sealed class DataHealthFieldSummary
    {
        /// <summary>Creates a field summary.</summary>
        /// <param name="fieldPath">Field path.</param>
        /// <param name="declaredType">Declared provider-neutral type name.</param>
        /// <param name="missing">Count of absent properties.</param>
        /// <param name="nullCount">Count of present nulls.</param>
        /// <param name="empty">Count of empty strings, arrays or objects.</param>
        /// <param name="observed">Count of present non-null values.</param>
        /// <param name="typeMismatch">True when an observed value kind does not fit the declared shape.</param>
        public DataHealthFieldSummary(string fieldPath, string declaredType, long missing, long nullCount, long empty, long observed, bool typeMismatch)
        {
            DeclaredType = declaredType;
            Empty = empty;
            FieldPath = fieldPath;
            Missing = missing;
            NullCount = nullCount;
            Observed = observed;
            TypeMismatch = typeMismatch;
        }

        /// <summary>Gets the declared provider-neutral type name.</summary>
        [JsonPropertyOrder(1)]
        public string DeclaredType { get; }

        /// <summary>Gets the count of empty strings, arrays or objects.</summary>
        [JsonPropertyOrder(4)]
        public long Empty { get; }

        /// <summary>Gets the field path.</summary>
        [JsonPropertyOrder(0)]
        public string FieldPath { get; }

        /// <summary>Gets the count of absent properties.</summary>
        [JsonPropertyOrder(2)]
        public long Missing { get; }

        /// <summary>Gets the count of present null values.</summary>
        [JsonPropertyOrder(3)]
        public long NullCount { get; }

        /// <summary>Gets the count of present non-null values.</summary>
        [JsonPropertyOrder(5)]
        public long Observed { get; }

        /// <summary>Gets whether an observed value kind does not fit the declared shape.</summary>
        [JsonPropertyOrder(6)]
        public bool TypeMismatch { get; }
    }

}
