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
}
