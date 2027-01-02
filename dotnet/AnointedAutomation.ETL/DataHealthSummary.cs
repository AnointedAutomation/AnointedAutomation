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

    /// <summary>The machine-readable health summary another recipe can take as its starting plan.</summary>
    public sealed class DataHealthSummary
    {
        private static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
        {
            WriteIndented = false,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        /// <summary>Creates a summary.</summary>
        /// <param name="objectName">Source object name.</param>
        /// <param name="schemaFingerprint">Profile fingerprint.</param>
        /// <param name="totalRecords">Records read.</param>
        /// <param name="reachedRecordLimit">True when reading stopped at the configured bound.</param>
        /// <param name="fields">Per-field sampled shape.</param>
        /// <param name="findingCounts">Exact finding counts.</param>
        public DataHealthSummary(
            string objectName,
            string schemaFingerprint,
            int totalRecords,
            bool reachedRecordLimit,
            IReadOnlyList<DataHealthFieldSummary> fields,
            IReadOnlyList<DataHealthFindingCount> findingCounts)
        {
            if (string.IsNullOrWhiteSpace(objectName)) { throw new ArgumentException("The summary object name must not be empty.", nameof(objectName)); }
            if (string.IsNullOrWhiteSpace(schemaFingerprint)) { throw new ArgumentException("The summary schema fingerprint must not be empty.", nameof(schemaFingerprint)); }
            if (fields == null) { throw new ArgumentNullException(nameof(fields)); }
            if (findingCounts == null) { throw new ArgumentNullException(nameof(findingCounts)); }

            FindingCounts = new ReadOnlyCollection<DataHealthFindingCount>(new List<DataHealthFindingCount>(findingCounts));
            Fields = new ReadOnlyCollection<DataHealthFieldSummary>(new List<DataHealthFieldSummary>(fields));
            ObjectName = objectName;
            ReachedRecordLimit = reachedRecordLimit;
            SchemaFingerprint = schemaFingerprint;
            TotalRecords = totalRecords;
        }

        /// <summary>Gets the per-field sampled shape.</summary>
        [JsonPropertyOrder(4)]
        public IReadOnlyList<DataHealthFieldSummary> Fields { get; }

        /// <summary>Gets the exact finding counts.</summary>
        [JsonPropertyOrder(5)]
        public IReadOnlyList<DataHealthFindingCount> FindingCounts { get; }

        /// <summary>Gets the source object name.</summary>
        [JsonPropertyOrder(0)]
        public string ObjectName { get; }

        /// <summary>Gets whether reading stopped at the configured bound.</summary>
        [JsonPropertyOrder(3)]
        public bool ReachedRecordLimit { get; }

        /// <summary>Gets the profile fingerprint.</summary>
        [JsonPropertyOrder(1)]
        public string SchemaFingerprint { get; }

        /// <summary>Gets the number of records read.</summary>
        [JsonPropertyOrder(2)]
        public int TotalRecords { get; }

        /// <summary>Serializes the summary to JSON.</summary>
        /// <returns>Stable summary JSON.</returns>
        public string ToJson()
        {
            return JsonSerializer.Serialize(this, SerializerOptions);
        }
    }

}
