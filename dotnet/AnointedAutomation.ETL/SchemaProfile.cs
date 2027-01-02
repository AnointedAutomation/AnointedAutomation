// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace AnointedAutomation.ETL
{

    /// <summary>A stable, provider-neutral fingerprint plus every provider detail of a discovered schema.</summary>
    public sealed class SchemaProfile
    {
        /// <summary>Creates a schema profile.</summary>
        /// <param name="name">Profile name.</param>
        /// <param name="providerName">Provider name.</param>
        /// <param name="capabilities">Provider capabilities.</param>
        /// <param name="objects">Discovered tables/collections.</param>
        public SchemaProfile(string name, string providerName, ProviderCapabilities capabilities, IReadOnlyList<SchemaObjectProfile> objects)
        {
            if (string.IsNullOrWhiteSpace(name)) { throw new ArgumentException("The profile name must not be empty.", nameof(name)); }
            if (string.IsNullOrWhiteSpace(providerName)) { throw new ArgumentException("The provider name must not be empty.", nameof(providerName)); }
            if (capabilities == null) { throw new ArgumentNullException(nameof(capabilities)); }
            Objects = ProfileLists.Copy(objects, "The schema profile");
            if (Objects.Count == 0) { throw new ArgumentException("The schema profile must declare at least one object.", nameof(objects)); }

            Capabilities = capabilities;
            Name = name;
            ProviderName = providerName;
            Dictionary<string, SchemaObjectProfile> byName = new Dictionary<string, SchemaObjectProfile>(StringComparer.Ordinal);
            for (int i = 0; i < Objects.Count; i++)
            {
                if (!byName.TryAdd(Objects[i].Name, Objects[i])) { throw new ArgumentException("The schema profile declares the object '" + Objects[i].Name + "' more than once.", nameof(objects)); }
            }
        }

        /// <summary>Gets the provider capabilities.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public ProviderCapabilities Capabilities { get; }

        /// <summary>Gets the profile name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>Gets the tables/collections.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<SchemaObjectProfile> Objects { get; }

        /// <summary>Gets the provider name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string ProviderName { get; }

        /// <summary>Finds an object by exact name.</summary>
        /// <param name="name">Object name.</param>
        /// <returns>The object, or null when it is absent.</returns>
        public SchemaObjectProfile? FindObject(string name)
        {
            if (name == null) { throw new ArgumentNullException(nameof(name)); }
            for (int i = 0; i < Objects.Count; i++)
            {
                if (string.Equals(Objects[i].Name, name, StringComparison.Ordinal)) { return Objects[i]; }
            }

            return null;
        }

        /// <summary>Returns a stable fingerprint of the whole profile (shape, keys, references, metadata and capabilities).</summary>
        /// <returns>Uppercase SHA-256 hex text.</returns>
        public string Fingerprint()
        {
            List<SchemaObjectProfile> ordered = new List<SchemaObjectProfile>(Objects);
            ordered.Sort((left, right) => string.CompareOrdinal(left.Name, right.Name));
            using (MemoryStream stream = new MemoryStream())
            {
                using (Utf8JsonWriter writer = new Utf8JsonWriter(stream))
                {
                    WriteFingerprint(writer, ordered);
                }

                return Convert.ToHexString(SHA256.HashData(stream.ToArray()));
            }
        }

        /// <summary>Finds an object by name or throws with a clear message.</summary>
        /// <param name="name">Object name.</param>
        /// <returns>The object.</returns>
        public SchemaObjectProfile RequireObject(string name)
        {
            SchemaObjectProfile? found = FindObject(name);
            if (found == null) { throw new ArgumentException("The schema profile '" + Name + "' has no object named '" + name + "'.", nameof(name)); }
            return found;
        }

        private void WriteFingerprint(Utf8JsonWriter writer, List<SchemaObjectProfile> ordered)
        {
            writer.WriteStartObject();
            writer.WriteString("name", Name);
            writer.WriteString("provider", ProviderName);
            writer.WriteBoolean("canRead", Capabilities.CanRead);
            writer.WriteBoolean("canWrite", Capabilities.CanWrite);
            writer.WriteBoolean("canUpsert", Capabilities.CanUpsert);
            writer.WriteBoolean("canReadBack", Capabilities.CanReadBack);
            writer.WriteBoolean("supportsTransactions", Capabilities.SupportsTransactions);
            writer.WriteStartArray("objects");
            for (int i = 0; i < ordered.Count; i++) { WriteObject(writer, ordered[i]); }
            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        private static void WriteObject(Utf8JsonWriter writer, SchemaObjectProfile profile)
        {
            writer.WriteStartObject();
            writer.WriteString("name", profile.Name);
            writer.WriteNumber("kind", (int)profile.Kind);
            writer.WriteBoolean("identifierCaseInsensitive", profile.IdentifierCaseInsensitive);
            writer.WriteStartArray("keys");
            List<string> keys = SortedNames(profile.KeyFields);
            for (int i = 0; i < keys.Count; i++) { writer.WriteStringValue(keys[i]); }
            writer.WriteEndArray();
            writer.WriteStartArray("fields");
            List<FieldProfile> fields = new List<FieldProfile>(profile.Fields);
            fields.Sort((left, right) => string.CompareOrdinal(left.Name, right.Name));
            for (int i = 0; i < fields.Count; i++) { WriteField(writer, fields[i]); }
            writer.WriteEndArray();
            writer.WriteStartArray("indexes");
            List<IndexProfile> indexes = new List<IndexProfile>(profile.Indexes);
            indexes.Sort((left, right) => string.CompareOrdinal(left.Name, right.Name));
            for (int i = 0; i < indexes.Count; i++)
            {
                writer.WriteStartObject();
                writer.WriteString("name", indexes[i].Name);
                writer.WriteBoolean("unique", indexes[i].Unique);
                WriteNames(writer, "fields", indexes[i].Fields);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteStartArray("references");
            List<ReferenceProfile> references = new List<ReferenceProfile>(profile.References);
            references.Sort((left, right) => string.CompareOrdinal(left.Name, right.Name));
            for (int i = 0; i < references.Count; i++)
            {
                writer.WriteStartObject();
                writer.WriteString("name", references[i].Name);
                writer.WriteString("fromObject", references[i].FromObject);
                writer.WriteString("toObject", references[i].ToObject);
                writer.WriteNumber("onDelete", (int)references[i].OnDelete);
                writer.WriteNumber("onUpdate", (int)references[i].OnUpdate);
                WriteNames(writer, "fromFields", references[i].FromFields);
                WriteNames(writer, "toFields", references[i].ToFields);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteStartArray("constraints");
            List<ConstraintProfile> constraints = new List<ConstraintProfile>(profile.Constraints);
            constraints.Sort((left, right) => string.CompareOrdinal(left.Name, right.Name));
            for (int i = 0; i < constraints.Count; i++)
            {
                writer.WriteStartObject();
                writer.WriteString("name", constraints[i].Name);
                writer.WriteNumber("kind", (int)constraints[i].Kind);
                writer.WriteString("detail", constraints[i].Detail);
                WriteNames(writer, "fields", constraints[i].Fields);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            WriteMetadata(writer, profile.ProviderMetadata);
            writer.WriteEndObject();
        }

        private static void WriteField(Utf8JsonWriter writer, FieldProfile field)
        {
            writer.WriteStartObject();
            writer.WriteString("name", field.Name);
            writer.WriteNumber("type", (int)field.Type);
            writer.WriteString("nativeType", field.NativeType);
            writer.WriteBoolean("nullable", field.Nullable);
            writer.WriteBoolean("isArray", field.IsArray);
            writer.WriteBoolean("identifierCaseInsensitive", field.IdentifierCaseInsensitive);
            WriteNullableNumber(writer, "maxLength", field.MaxLength);
            WriteNullableNumber(writer, "precision", field.Precision);
            WriteNullableNumber(writer, "scale", field.Scale);
            writer.WriteString("timeZone", field.TimeZone);
            WriteMetadata(writer, field.ProviderMetadata);
            writer.WriteEndObject();
        }

        private static void WriteNullableNumber(Utf8JsonWriter writer, string name, int? value)
        {
            if (value == null) { writer.WriteNull(name); }
            else { writer.WriteNumber(name, value.Value); }
        }

        private static void WriteNames(Utf8JsonWriter writer, string name, IReadOnlyList<string> names)
        {
            writer.WriteStartArray(name);
            for (int i = 0; i < names.Count; i++) { writer.WriteStringValue(names[i]); }
            writer.WriteEndArray();
        }

        private static void WriteMetadata(Utf8JsonWriter writer, IReadOnlyDictionary<string, string> metadata)
        {
            List<KeyValuePair<string, string>> pairs = new List<KeyValuePair<string, string>>(metadata);
            pairs.Sort((left, right) => string.CompareOrdinal(left.Key, right.Key));
            writer.WriteStartObject("providerMetadata");
            for (int i = 0; i < pairs.Count; i++) { writer.WriteString(pairs[i].Key, pairs[i].Value); }
            writer.WriteEndObject();
        }

        private static List<string> SortedNames(IReadOnlyList<string> names)
        {
            List<string> sorted = new List<string>(names);
            sorted.Sort(string.CompareOrdinal);
            return sorted;
        }
    }
}
