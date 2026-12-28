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
    /// <summary>Declared target field type for explicit validation.</summary>
    public enum FieldType
    {
        /// <summary>The type was not specified.</summary>
        Unknown = 0,
        /// <summary>Text.</summary>
        String = 1,
        /// <summary>Whole number.</summary>
        Integer = 2,
        /// <summary>Decimal number with explicit precision/scale.</summary>
        Decimal = 3,
        /// <summary>Boolean.</summary>
        Boolean = 4,
        /// <summary>UTC timestamp.</summary>
        DateTimeUtc = 5,
        /// <summary>Binary bytes (base64 in JSON).</summary>
        Binary = 6,
        /// <summary>JSON array/object value.</summary>
        Json = 7
    }

    /// <summary>One declared field in a schema/capability description.</summary>
    public sealed class FieldSchema
    {
        /// <summary>Creates a field schema.</summary>
        /// <param name="name">Field name.</param>
        /// <param name="type">Declared type.</param>
        /// <param name="required">True when null/missing is invalid for target apply.</param>
        /// <param name="scale">Decimal scale when <paramref name="type"/> is Decimal.</param>
        public FieldSchema(string name, FieldType type, bool required, int? scale)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("The field name must not be empty.", nameof(name));
            }

            if (type == FieldType.Unknown)
            {
                throw new ArgumentException("The field type must be specified for '" + name + "'.", nameof(type));
            }

            if (type == FieldType.Decimal)
            {
                if (scale == null || scale.Value < 0 || scale.Value > 28)
                {
                    throw new ArgumentOutOfRangeException(nameof(scale), "Decimal field '" + name + "' requires a scale from 0 to 28.");
                }
            }
            else if (scale != null)
            {
                throw new ArgumentException("Scale is only valid for Decimal field '" + name + "'.", nameof(scale));
            }

            if (type == FieldType.Decimal && scale == null)
            {
                throw new ArgumentOutOfRangeException(nameof(scale), "Decimal field '" + name + "' requires a scale from 0 to 28.");
            }

            Name = name;
            Type = type;
            Required = required;
            Scale = scale;
        }

        /// <summary>Gets the field name.</summary>
        [JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>Gets whether the field is required.</summary>
        [JsonPropertyOrder(2)]
        public bool Required { get; }

        /// <summary>Gets the decimal scale.</summary>
        [JsonPropertyOrder(3)]
        public int? Scale { get; }

        /// <summary>Gets the declared type.</summary>
        [JsonPropertyOrder(1)]
        public FieldType Type { get; }
    }

    /// <summary>Schema discovered or declared for a source/target.</summary>
    public sealed class DataSchema
    {
        /// <summary>Creates a schema.</summary>
        /// <param name="name">Schema/resource name.</param>
        /// <param name="fields">Fields.</param>
        public DataSchema(string name, IReadOnlyList<FieldSchema> fields)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("The schema name must not be empty.", nameof(name));
            }

            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            List<FieldSchema> copy = new List<FieldSchema>(fields.Count);
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < fields.Count; i++)
            {
                FieldSchema field = fields[i];
                if (field == null)
                {
                    throw new ArgumentException("The schema contains a null field.", nameof(fields));
                }

                if (!names.Add(field.Name))
                {
                    throw new ArgumentException("The schema contains duplicate field '" + field.Name + "'.", nameof(fields));
                }

                copy.Add(field);
            }

            Name = name;
            Fields = new ReadOnlyCollection<FieldSchema>(copy);
        }

        /// <summary>Gets the fields.</summary>
        [JsonPropertyOrder(1)]
        public IReadOnlyList<FieldSchema> Fields { get; }

        /// <summary>Gets the schema name.</summary>
        [JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>Returns a stable fingerprint for plan validation.</summary>
        public string Fingerprint()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(Name);
            sb.Append('|');
            for (int i = 0; i < Fields.Count; i++)
            {
                FieldSchema field = Fields[i];
                if (i > 0)
                {
                    sb.Append(';');
                }

                sb.Append(field.Name);
                sb.Append(':');
                sb.Append(field.Type);
                sb.Append(':');
                sb.Append(field.Required ? "1" : "0");
                sb.Append(':');
                sb.Append(field.Scale.HasValue ? field.Scale.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty);
            }

            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())));
        }
    }

    /// <summary>Provider capability declaration.</summary>
    public sealed class ProviderCapabilities
    {
        /// <summary>Creates capabilities.</summary>
        public ProviderCapabilities(bool canRead, bool canWrite, bool canUpsert, bool canReadBack, bool supportsTransactions)
        {
            CanRead = canRead;
            CanWrite = canWrite;
            CanUpsert = canUpsert;
            CanReadBack = canReadBack;
            SupportsTransactions = supportsTransactions;
        }

        /// <summary>Gets whether reads are supported.</summary>
        [JsonPropertyOrder(0)] public bool CanRead { get; }
        /// <summary>Gets whether readback reconciliation is supported.</summary>
        [JsonPropertyOrder(3)] public bool CanReadBack { get; }
        /// <summary>Gets whether upsert is supported.</summary>
        [JsonPropertyOrder(2)] public bool CanUpsert { get; }
        /// <summary>Gets whether writes are supported.</summary>
        [JsonPropertyOrder(1)] public bool CanWrite { get; }
        /// <summary>Gets whether atomic transactions are supported.</summary>
        [JsonPropertyOrder(4)] public bool SupportsTransactions { get; }
    }

    /// <summary>A typed source record with stable identity.</summary>
    public sealed class SourceRecord
    {
        /// <summary>Creates a source record.</summary>
        /// <param name="sourceId">Stable source identity.</param>
        /// <param name="data">Record payload; null is not a valid record body.</param>
        public SourceRecord(string sourceId, JsonObject data)
        {
            if (string.IsNullOrWhiteSpace(sourceId))
            {
                throw new ArgumentException("The source id must not be empty.", nameof(sourceId));
            }

            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            SourceId = sourceId;
            Data = data;
        }

        /// <summary>Gets the payload.</summary>
        [JsonPropertyOrder(1)]
        public JsonObject Data { get; }

        /// <summary>Gets the stable source identity.</summary>
        [JsonPropertyOrder(0)]
        public string SourceId { get; }
    }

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

    /// <summary>JSON converter for <see cref="MigrationPlan"/>.</summary>
    public sealed class MigrationPlanJsonConverter : System.Text.Json.Serialization.JsonConverter<MigrationPlan>
    {
        private const string MappingsPropertyName = "Mappings";
        private const string TargetSchemaPropertyName = "TargetSchema";
        /// <summary>Reads a migration plan.</summary>
        public override MigrationPlan Read(ref System.Text.Json.Utf8JsonReader reader, Type typeToConvert, System.Text.Json.JsonSerializerOptions options)
        {
            using System.Text.Json.JsonDocument doc = System.Text.Json.JsonDocument.ParseValue(ref reader);
            System.Text.Json.Nodes.JsonObject obj = System.Text.Json.Nodes.JsonNode.Parse(doc.RootElement.GetRawText())!.AsObject();
            MigrationPlanSpec spec = new MigrationPlanSpec
            {
                PlanVersion = GetString(obj, "PlanVersion"),
                Name = GetString(obj, "Name"),
                SourceSchemaName = GetString(obj, "SourceSchemaName"),
                TargetSchemaName = GetString(obj, "TargetSchemaName"),
                SourceKeyField = GetString(obj, "SourceKeyField"),
                TargetKeyField = GetString(obj, "TargetKeyField"),
                ApplyMode = GetEnum<ApplyMode>(obj, "ApplyMode"),
                DuplicatePolicy = GetEnum<DuplicatePolicy>(obj, "DuplicatePolicy"),
                BatchSize = GetInt(obj, "BatchSize"),
                Mappings = System.Text.Json.JsonSerializer.Deserialize<List<FieldMapping>>(obj[MappingsPropertyName] == null ? "[]" : obj[MappingsPropertyName]!.ToJsonString(), options) ?? throw new System.InvalidOperationException(MappingsPropertyName + " is required."),
                TargetSchema = System.Text.Json.JsonSerializer.Deserialize<List<FieldSchema>>(obj[TargetSchemaPropertyName] == null ? "[]" : obj[TargetSchemaPropertyName]!.ToJsonString(), options) ?? throw new System.InvalidOperationException(TargetSchemaPropertyName + " is required.")
            };
            return new MigrationPlan(spec);
        }

        /// <summary>Writes a migration plan.</summary>
        public override void Write(System.Text.Json.Utf8JsonWriter writer, MigrationPlan value, System.Text.Json.JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteString("PlanVersion", value.PlanVersion);
            writer.WriteString("Name", value.Name);
            writer.WriteString("SourceSchemaName", value.SourceSchemaName);
            writer.WriteString("TargetSchemaName", value.TargetSchemaName);
            writer.WriteString("SourceKeyField", value.SourceKeyField);
            writer.WriteString("TargetKeyField", value.TargetKeyField);
            writer.WriteNumber("ApplyMode", (int)value.ApplyMode);
            writer.WriteNumber("DuplicatePolicy", (int)value.DuplicatePolicy);
            writer.WriteNumber("BatchSize", value.BatchSize);
            writer.WritePropertyName(MappingsPropertyName);
            System.Text.Json.JsonSerializer.Serialize(writer, value.Mappings, options);
            writer.WritePropertyName(TargetSchemaPropertyName);
            System.Text.Json.JsonSerializer.Serialize(writer, value.TargetSchema, options);
            writer.WriteEndObject();
        }

        private static string GetString(System.Text.Json.Nodes.JsonObject obj, string name)
        {
            System.Text.Json.Nodes.JsonNode? node = obj[name];
            return node == null ? string.Empty : node.GetValue<string>();
        }

        private static int GetInt(System.Text.Json.Nodes.JsonObject obj, string name)
        {
            System.Text.Json.Nodes.JsonNode? node = obj[name];
            return node == null ? 0 : node.GetValue<int>();
        }

        private static T GetEnum<T>(System.Text.Json.Nodes.JsonObject obj, string name) where T : struct, Enum
        {
            System.Text.Json.Nodes.JsonNode? node = obj[name];
            if (node == null) { return default; }
            if (node is System.Text.Json.Nodes.JsonValue v && v.TryGetValue<int>(out int i))
            {
                return (T)Enum.ToObject(typeof(T), i);
            }

            return default;
        }
    }

    /// <summary>Result of schema compatibility validation between source and target.</summary>
    public sealed class SchemaCompatibility
    {
        /// <summary>Creates a compatibility report.</summary>
        /// <param name="isCompatible">True when no compatibility issue was found.</param>
        /// <param name="issues">Compatibility issues; empty when compatible.</param>
        /// <param name="sourceSchemaName">Source schema name that was validated.</param>
        /// <param name="targetSchemaName">Target schema name that was validated.</param>
        public SchemaCompatibility(bool isCompatible, IReadOnlyList<string> issues, string sourceSchemaName, string targetSchemaName)
        {
            if (issues == null) { throw new ArgumentNullException(nameof(issues)); }
            if (string.IsNullOrWhiteSpace(sourceSchemaName)) { throw new ArgumentException("The source schema name must not be empty.", nameof(sourceSchemaName)); }
            if (string.IsNullOrWhiteSpace(targetSchemaName)) { throw new ArgumentException("The target schema name must not be empty.", nameof(targetSchemaName)); }
            List<string> copy = new List<string>(issues.Count);
            for (int i = 0; i < issues.Count; i++)
            {
                string issue = issues[i];
                if (issue == null) { throw new ArgumentException("The issue list contains a null issue.", nameof(issues)); }
                copy.Add(issue);
            }

            IsCompatible = isCompatible;
            Issues = new ReadOnlyCollection<string>(copy);
            SourceSchemaName = sourceSchemaName;
            TargetSchemaName = targetSchemaName;
        }

        /// <summary>Gets whether the schemas are compatible.</summary>
        public bool IsCompatible { get; }

        /// <summary>Gets the compatibility issues.</summary>
        public IReadOnlyList<string> Issues { get; }

        /// <summary>Gets the source schema name.</summary>
        public string SourceSchemaName { get; }

        /// <summary>Gets the target schema name.</summary>
        public string TargetSchemaName { get; }
    }

    /// <summary>Input values for creating a <see cref="MigrationPlan"/>.</summary>
    public sealed class MigrationPlanSpec
    {
        /// <summary>Gets or sets apply mode.</summary>
        public ApplyMode ApplyMode { get; set; }
        /// <summary>Gets or sets batch size.</summary>
        public int BatchSize { get; set; }
        /// <summary>Gets or sets duplicate policy.</summary>
        public DuplicatePolicy DuplicatePolicy { get; set; }
        /// <summary>Gets or sets mappings.</summary>
        public IReadOnlyList<FieldMapping> Mappings { get; set; } = Array.Empty<FieldMapping>();
        /// <summary>Gets or sets plan name.</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>Gets or sets plan version.</summary>
        public string PlanVersion { get; set; } = string.Empty;
        /// <summary>Gets or sets source key field.</summary>
        public string SourceKeyField { get; set; } = string.Empty;
        /// <summary>Gets or sets source schema name.</summary>
        public string SourceSchemaName { get; set; } = string.Empty;
        /// <summary>Gets or sets target key field.</summary>
        public string TargetKeyField { get; set; } = string.Empty;
        /// <summary>Gets or sets target schema.</summary>
        public IReadOnlyList<FieldSchema> TargetSchema { get; set; } = Array.Empty<FieldSchema>();
        /// <summary>Gets or sets target schema name.</summary>
        public string TargetSchemaName { get; set; } = string.Empty;
    }
}
