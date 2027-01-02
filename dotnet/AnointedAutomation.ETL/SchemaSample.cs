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

    /// <summary>A bounded sample of a source: count estimates only, never raw values.</summary>
    public sealed class SchemaSample
    {
        /// <summary>Creates a sample result.</summary>
        /// <param name="schemaFingerprint">The profile fingerprint the sample belongs to.</param>
        /// <param name="maxRecords">The read bound.</param>
        /// <param name="sampledRecords">The number of records read.</param>
        /// <param name="reachedLimit">True when the read stopped at the bound, so more records may exist.</param>
        /// <param name="fields">Per-field counts.</param>
        public SchemaSample(string schemaFingerprint, int maxRecords, int sampledRecords, bool reachedLimit, IReadOnlyList<FieldSample> fields)
        {
            if (string.IsNullOrWhiteSpace(schemaFingerprint)) { throw new ArgumentException("The schema fingerprint must not be empty.", nameof(schemaFingerprint)); }
            if (maxRecords < 1) { throw new ArgumentOutOfRangeException(nameof(maxRecords), "The record bound must be at least 1."); }
            if (sampledRecords < 0 || sampledRecords > maxRecords) { throw new ArgumentOutOfRangeException(nameof(sampledRecords), "The sampled count must be from 0 to the record bound."); }
            if (fields == null) { throw new ArgumentNullException(nameof(fields)); }
            for (int i = 0; i < fields.Count; i++)
            {
                if (fields[i] == null) { throw new ArgumentException("The sample contains a null field entry.", nameof(fields)); }
            }

            Fields = new ReadOnlyCollection<FieldSample>(new List<FieldSample>(fields));
            MaxRecords = maxRecords;
            ReachedLimit = reachedLimit;
            SampledRecords = sampledRecords;
            SchemaFingerprint = schemaFingerprint;
        }

        /// <summary>Gets the per-field counts.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<FieldSample> Fields { get; }

        /// <summary>Gets the read bound.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int MaxRecords { get; }

        /// <summary>Gets whether the read stopped at the bound, so more records may exist.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public bool ReachedLimit { get; }

        /// <summary>Gets the number of records read.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public int SampledRecords { get; }

        /// <summary>Gets the profile fingerprint the sample belongs to; a changed profile invalidates the estimate.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string SchemaFingerprint { get; }
    }
}
