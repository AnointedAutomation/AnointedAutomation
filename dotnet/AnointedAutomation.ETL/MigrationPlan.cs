// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using AnointedAutomation.DataMapper;

namespace AnointedAutomation.ETL
{

    /// <summary>Serializable migration plan. The plan is the contract consumed by CLI/GUI.</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(MigrationPlanJsonConverter))]
    public sealed class MigrationPlan
    {
        /// <summary>Creates a migration plan.</summary>
        public MigrationPlan(MigrationPlanSpec spec)
        {
            if (spec == null) { throw new ArgumentNullException(nameof(spec)); }
            PlanVersion = Require(spec.PlanVersion, nameof(spec.PlanVersion));
            Name = Require(spec.Name, nameof(spec.Name));
            SourceSchemaName = Require(spec.SourceSchemaName, nameof(spec.SourceSchemaName));
            TargetSchemaName = Require(spec.TargetSchemaName, nameof(spec.TargetSchemaName));
            SourceKeyField = Require(spec.SourceKeyField, nameof(spec.SourceKeyField));
            TargetKeyField = Require(spec.TargetKeyField, nameof(spec.TargetKeyField));
            if (spec.ApplyMode == ApplyMode.Unknown) { throw new ArgumentException("The apply mode must be specified.", nameof(spec)); }
            if (spec.DuplicatePolicy == DuplicatePolicy.Unknown) { throw new ArgumentException("The duplicate policy must be specified.", nameof(spec)); }
            if (spec.BatchSize < 1 || spec.BatchSize > 10000) { throw new ArgumentOutOfRangeException(nameof(spec), "Batch size must be from 1 to 10000."); }
            ApplyMode = spec.ApplyMode;
            DuplicatePolicy = spec.DuplicatePolicy;
            BatchSize = spec.BatchSize;
            Mappings = CopyMappings(spec.Mappings);
            TargetSchema = CopySchema(spec.TargetSchema);
        }

        /// <summary>Gets the apply mode.</summary>
        [JsonPropertyOrder(6)] public ApplyMode ApplyMode { get; }
        /// <summary>Gets the bounded batch size.</summary>
        [JsonPropertyOrder(8)] public int BatchSize { get; }
        /// <summary>Gets the duplicate policy.</summary>
        [JsonPropertyOrder(7)] public DuplicatePolicy DuplicatePolicy { get; }
        /// <summary>Gets the field mappings.</summary>
        [JsonPropertyOrder(9)] public IReadOnlyList<FieldMapping> Mappings { get; }
        /// <summary>Gets the plan name.</summary>
        [JsonPropertyOrder(1)] public string Name { get; }
        /// <summary>Gets the plan contract version.</summary>
        [JsonPropertyOrder(0)] public string PlanVersion { get; }
        /// <summary>Gets the source key field path.</summary>
        [JsonPropertyOrder(4)] public string SourceKeyField { get; }
        /// <summary>Gets the source schema name.</summary>
        [JsonPropertyOrder(2)] public string SourceSchemaName { get; }
        /// <summary>Gets the target key field path.</summary>
        [JsonPropertyOrder(5)] public string TargetKeyField { get; }
        /// <summary>Gets the declared target schema.</summary>
        [JsonPropertyOrder(10)] public IReadOnlyList<FieldSchema> TargetSchema { get; }
        /// <summary>Gets the target schema name.</summary>
        [JsonPropertyOrder(3)] public string TargetSchemaName { get; }

        /// <summary>Returns a stable hash for resume/revalidation.</summary>
        public string ComputePlanHash()
        {
            JsonSerializerOptions options = new JsonSerializerOptions { WriteIndented = false };
            string json = JsonSerializer.Serialize(this, options);
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
        }

        /// <summary>Validates that the supplied schema names match the plan and that every mapping resolves to a declared target field.</summary>
        /// <param name="sourceSchemaName">Discovered source schema name; must equal the plan's source schema name.</param>
        /// <param name="targetSchemaName">Declared target schema name; must equal the plan's target schema name.</param>
        /// <returns>Compatibility report with any mismatches.</returns>
        public SchemaCompatibility ValidateSchemaCompatibility(string sourceSchemaName, string targetSchemaName)
        {
            List<string> issues = new List<string>();
            if (!string.Equals(sourceSchemaName, SourceSchemaName, StringComparison.Ordinal))
            {
                issues.Add("Source schema name '" + sourceSchemaName + "' does not match the plan's '" + SourceSchemaName + "'.");
            }

            if (!string.Equals(targetSchemaName, TargetSchemaName, StringComparison.Ordinal))
            {
                issues.Add("Target schema name '" + targetSchemaName + "' does not match the plan's '" + TargetSchemaName + "'.");
            }

            foreach (FieldMapping mapping in Mappings)
            {
                AppendMappingIssue(issues, mapping);
            }

            return new SchemaCompatibility(issues.Count == 0, issues, sourceSchemaName, targetSchemaName);
        }

        private void AppendMappingIssue(List<string> issues, FieldMapping mapping)
        {
            FieldSchema? targetField = TargetSchema.FirstOrDefault(tf => string.Equals(tf.Name, mapping.TargetPath, StringComparison.OrdinalIgnoreCase));
            if (targetField == null)
            {
                issues.Add("Mapping '" + mapping.SourcePath + "' → '" + mapping.TargetPath + "': target field not found in target schema.");
                return;
            }

            if (mapping.IsRequired && !targetField.Required)
            {
                issues.Add("Mapping '" + mapping.SourcePath + "' → '" + targetField.Name + "': target field is not required but mapping marks it as required.");
            }
        }

        private static IReadOnlyList<FieldMapping> CopyMappings(IReadOnlyList<FieldMapping> mappings)
        {
            if (mappings == null) { throw new ArgumentNullException(nameof(mappings)); }
            List<FieldMapping> copy = new List<FieldMapping>(mappings.Count);
            for (int i = 0; i < mappings.Count; i++)
            {
                FieldMapping mapping = mappings[i];
                if (mapping == null) { throw new ArgumentException("The mapping list contains a null mapping.", nameof(mappings)); }
                copy.Add(mapping);
            }

            return new ReadOnlyCollection<FieldMapping>(copy);
        }

        private static IReadOnlyList<FieldSchema> CopySchema(IReadOnlyList<FieldSchema> fields)
        {
            if (fields == null) { throw new ArgumentNullException(nameof(fields)); }
            List<FieldSchema> copy = new List<FieldSchema>(fields.Count);
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < fields.Count; i++)
            {
                FieldSchema field = fields[i];
                if (field == null) { throw new ArgumentException("The target schema contains a null field.", nameof(fields)); }
                if (!names.Add(field.Name)) { throw new ArgumentException("The target schema contains duplicate field '" + field.Name + "'.", nameof(fields)); }
                copy.Add(field);
            }

            return new ReadOnlyCollection<FieldSchema>(copy);
        }

        private static string Require(string value, string name)
        {
            if (string.IsNullOrWhiteSpace(value)) { throw new ArgumentException("The value must not be empty.", name); }
            return value;
        }
    }
}
