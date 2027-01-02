// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{

    /// <summary>One field's bounded sample counts. No value is ever recorded.</summary>
    public sealed class FieldSample
    {
        /// <summary>Creates a field sample.</summary>
        /// <param name="fieldPath">The dotted field path.</param>
        /// <param name="missing">Records where the property is absent.</param>
        /// <param name="nullCount">Records where the property is present and null.</param>
        /// <param name="empty">Records where the value is an empty string, array or object.</param>
        /// <param name="observed">Records where the value is present and not null.</param>
        /// <param name="valueKinds">Observed value kind counts, checked against the declared field.</param>
        public FieldSample(string fieldPath, long missing, long nullCount, long empty, long observed, FieldValueKindCounts valueKinds)
        {
            if (string.IsNullOrWhiteSpace(fieldPath)) { throw new ArgumentException("The field path must not be empty.", nameof(fieldPath)); }
            if (missing < 0 || nullCount < 0 || empty < 0 || observed < 0) { throw new ArgumentOutOfRangeException(nameof(fieldPath), "The sample counts of '" + fieldPath + "' must not be negative."); }
            if (valueKinds == null) { throw new ArgumentNullException(nameof(valueKinds)); }
            Empty = empty;
            FieldPath = fieldPath;
            Missing = missing;
            NullCount = nullCount;
            Observed = observed;
            ValueKinds = valueKinds;
        }

        /// <summary>Gets the count of empty values.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public long Empty { get; }

        /// <summary>Gets the field path.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string FieldPath { get; }

        /// <summary>Gets the count of records where the property is absent.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public long Missing { get; }

        /// <summary>Gets the count of present null values.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public long NullCount { get; }

        /// <summary>Gets the count of present, non-null values.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public long Observed { get; }

        /// <summary>Gets whether an observed value kind does not fit the declared type and list shape, such as numbers in a declared string field.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public bool TypeMismatch { get { return ValueKinds.TypeMismatch; } }

        /// <summary>Gets the observed value kind counts.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public FieldValueKindCounts ValueKinds { get; }
    }
}
