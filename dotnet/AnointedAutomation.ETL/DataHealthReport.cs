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

    /// <summary>One read-only health run: counts, a small redacted sample per finding and a machine-readable summary.</summary>
    public sealed class DataHealthReport
    {
        private static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
        {
            WriteIndented = false,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        /// <summary>Creates a report from a completed read-only health run.</summary>
        /// <param name="recipe">The validated recipe.</param>
        /// <param name="source">The read-only source adapter.</param>
        /// <param name="schemaFingerprint">Source profile fingerprint.</param>
        /// <param name="totalRecords">Records read.</param>
        /// <param name="reachedRecordLimit">True when reading stopped at the configured bound.</param>
        /// <param name="schemaSample">Schema counts from the bounded sampler.</param>
        /// <param name="findings">Findings in deterministic recipe order.</param>
        public DataHealthReport(
            DataHealthRecipe recipe,
            ISourceAdapter source,
            string schemaFingerprint,
            int totalRecords,
            bool reachedRecordLimit,
            SchemaSample schemaSample,
            IReadOnlyList<DataHealthFinding> findings)
        {
            if (recipe == null) { throw new ArgumentNullException(nameof(recipe)); }
            if (source == null) { throw new ArgumentNullException(nameof(source)); }
            if (schemaSample == null) { throw new ArgumentNullException(nameof(schemaSample)); }
            if (findings == null) { throw new ArgumentNullException(nameof(findings)); }

            List<DataHealthFinding> findingCopy = new List<DataHealthFinding>(findings);
            List<DataHealthFieldSummary> fields = new List<DataHealthFieldSummary>(schemaSample.Fields.Count);
            for (int i = 0; i < schemaSample.Fields.Count; i++)
            {
                FieldSample field = schemaSample.Fields[i];
                fields.Add(new DataHealthFieldSummary(
                    field.FieldPath,
                    field.ValueKinds.DeclaredType.ToString(),
                    field.Missing,
                    field.NullCount,
                    field.Empty,
                    field.Observed,
                    field.TypeMismatch));
            }

            List<DataHealthFindingCount> counts = new List<DataHealthFindingCount>(findingCopy.Count);
            for (int i = 0; i < findingCopy.Count; i++)
            {
                DataHealthFinding finding = findingCopy[i];
                counts.Add(new DataHealthFindingCount(finding.Kind, finding.Field, finding.RuleId, finding.Count));
            }

            Findings = new ReadOnlyCollection<DataHealthFinding>(findingCopy);
            ObjectName = recipe.ObjectName;
            PlanVersion = recipe.PlanVersion;
            ReadOnly = true;
            RecipeName = recipe.Name;
            ReachedRecordLimit = reachedRecordLimit;
            SchemaFingerprint = schemaFingerprint;
            SchemaSample = schemaSample;
            SourceAllowsWrite = source.Capabilities.CanWrite;
            SourceName = source.Name;
            TotalRecords = totalRecords;
            Summary = new DataHealthSummary(recipe.ObjectName, schemaFingerprint, totalRecords, reachedRecordLimit, fields, counts);
        }

        /// <summary>Gets the findings in deterministic recipe order.</summary>
        [JsonPropertyOrder(9)]
        public IReadOnlyList<DataHealthFinding> Findings { get; }

        /// <summary>Gets the source object name.</summary>
        [JsonPropertyOrder(2)]
        public string ObjectName { get; }

        /// <summary>Gets the recipe plan version.</summary>
        [JsonPropertyOrder(0)]
        public string PlanVersion { get; }

        /// <summary>Gets whether the run was read-only; this is always true.</summary>
        [JsonPropertyOrder(6)]
        public bool ReadOnly { get; }

        /// <summary>Gets the recipe name.</summary>
        [JsonPropertyOrder(1)]
        public string RecipeName { get; }

        /// <summary>Gets whether reading stopped at the configured record bound.</summary>
        [JsonPropertyOrder(5)]
        public bool ReachedRecordLimit { get; }

        /// <summary>Gets the source profile fingerprint.</summary>
        [JsonPropertyOrder(4)]
        public string SchemaFingerprint { get; }

        /// <summary>Gets the bounded schema sample; it contains counts only.</summary>
        [JsonPropertyOrder(8)]
        public SchemaSample SchemaSample { get; }

        /// <summary>Gets whether the source declared write permission; the run still read only.</summary>
        [JsonPropertyOrder(7)]
        public bool SourceAllowsWrite { get; }

        /// <summary>Gets the source adapter name.</summary>
        [JsonPropertyOrder(3)]
        public string SourceName { get; }

        /// <summary>Gets the record count examined.</summary>
        [JsonPropertyOrder(10)]
        public int TotalRecords { get; }

        /// <summary>Gets the machine-readable summary another recipe can take as its starting plan.</summary>
        [JsonPropertyOrder(11)]
        public DataHealthSummary Summary { get; }

        /// <summary>Serializes the report to JSON.</summary>
        /// <returns>Stable report JSON without raw values unless the caller explicitly opted out.</returns>
        public string ToJson()
        {
            return JsonSerializer.Serialize(this, SerializerOptions);
        }
    }
}
