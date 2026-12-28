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
    /// <summary>An adapter that can report a full schema profile instead of a flat <see cref="DataSchema"/>.</summary>
    public interface ISchemaProfileProvider
    {
        /// <summary>Discovers the full schema profile: objects, keys, indexes, references, constraints and metadata.</summary>
        /// <param name="cancellationToken">Cancellation token; the caller supplies its timeout.</param>
        /// <returns>The discovered profile.</returns>
        Task<SchemaProfile> ProfileSchemaAsync(CancellationToken cancellationToken);
    }

    /// <summary>Builds a profile from data that a provider already discovered.</summary>
    public static class SchemaProfiler
    {
        /// <summary>Builds a profile from a flat <see cref="DataSchema"/> that carries no provider metadata.</summary>
        /// <param name="schema">Discovered schema; every field becomes one object field.</param>
        /// <param name="kind">Whether the schema is a table or a collection.</param>
        /// <param name="keyFieldName">The field that gives each row its identity.</param>
        /// <param name="capabilities">Provider capabilities.</param>
        /// <returns>The profile.</returns>
        public static SchemaProfile FromDataSchema(DataSchema schema, SchemaObjectKind kind, string keyFieldName, ProviderCapabilities capabilities)
        {
            return FromDataSchema(schema, kind, keyFieldName, capabilities, new Dictionary<string, string>(StringComparer.Ordinal));
        }

        /// <summary>Builds a profile from a flat <see cref="DataSchema"/> and keeps provider metadata as opaque text.</summary>
        /// <param name="schema">Discovered schema; every field becomes one object field.</param>
        /// <param name="kind">Whether the schema is a table or a collection.</param>
        /// <param name="keyFieldName">The field that gives each row its identity.</param>
        /// <param name="capabilities">Provider capabilities.</param>
        /// <param name="providerMetadata">Provider metadata; values are never evaluated.</param>
        /// <returns>The profile.</returns>
        public static SchemaProfile FromDataSchema(DataSchema schema, SchemaObjectKind kind, string keyFieldName, ProviderCapabilities capabilities, IReadOnlyDictionary<string, string> providerMetadata)
        {
            if (schema == null) { throw new ArgumentNullException(nameof(schema)); }
            if (schema.Fields == null) { throw new ArgumentException("The schema must declare its fields.", nameof(schema)); }

            List<FieldProfile> fields = new List<FieldProfile>(schema.Fields.Count);
            for (int i = 0; i < schema.Fields.Count; i++)
            {
                FieldSchema field = schema.Fields[i];
                FieldProfileSpec spec = new FieldProfileSpec
                {
                    IdentifierCaseInsensitive = false,
                    IsArray = false,
                    MaxLength = null,
                    Name = field.Name,
                    NativeType = field.Type.ToString(),
                    Nullable = !field.Required,
                    Precision = null,
                    ProviderMetadata = new Dictionary<string, string>(StringComparer.Ordinal),
                    Scale = field.Scale,
                    TimeZone = null,
                    Type = field.Type
                };
                fields.Add(new FieldProfile(spec));
            }

            SchemaObjectProfile profile = new SchemaObjectProfile(new SchemaObjectProfileSpec
            {
                Constraints = Array.Empty<ConstraintProfile>(),
                Fields = fields,
                IdentifierCaseInsensitive = false,
                Indexes = Array.Empty<IndexProfile>(),
                KeyFields = new[] { keyFieldName },
                Kind = kind,
                Name = schema.Name,
                ProviderMetadata = providerMetadata,
                References = Array.Empty<ReferenceProfile>()
            });
            return new SchemaProfile(schema.Name, schema.Name, capabilities, new[] { profile });
        }
    }

    /// <summary>
    /// Counts of the JSON value kinds observed in one sampled field, checked against the declared field. No value is
    /// ever recorded.
    /// </summary>
    public sealed class FieldValueKindCounts
    {
        /// <summary>Creates observed value kind counts and checks them against the declared field.</summary>
        /// <param name="declaredType">The declared provider-neutral type of the field.</param>
        /// <param name="isArray">True when the declared field holds a list of values.</param>
        /// <param name="text">Records whose value is a JSON string.</param>
        /// <param name="number">Records whose value is a JSON number.</param>
        /// <param name="boolean">Records whose value is true or false.</param>
        /// <param name="array">Records whose value is a JSON array.</param>
        /// <param name="objects">Records whose value is a JSON object.</param>
        public FieldValueKindCounts(FieldType declaredType, bool isArray, long text, long number, long boolean, long array, long objects)
        {
            if (declaredType == FieldType.Unknown) { throw new ArgumentException("The declared field type must be specified.", nameof(declaredType)); }
            if (text < 0 || number < 0 || boolean < 0 || array < 0 || objects < 0) { throw new ArgumentOutOfRangeException(nameof(text), "The value kind counts must not be negative."); }
            DeclaredType = declaredType;
            IsArray = isArray;
            Text = text;
            Number = number;
            Boolean = boolean;
            Array = array;
            Object = objects;
            TypeMismatch = !MatchesDeclaredShape();
        }

        /// <summary>Gets the count of observed JSON arrays.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public long Array { get; }

        /// <summary>Gets the count of observed true/false values.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public long Boolean { get; }

        /// <summary>Gets the declared provider-neutral type the counts are checked against.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public FieldType DeclaredType { get; }

        /// <summary>Gets whether the declared field holds a list of values.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool IsArray { get; }

        /// <summary>Gets the count of observed JSON numbers.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public long Number { get; }

        /// <summary>Gets the count of observed JSON objects.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public long Object { get; }

        /// <summary>Gets the count of observed JSON strings.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public long Text { get; }

        /// <summary>Gets whether an observed value kind does not fit the declared type and list shape, such as numbers in a declared string field.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public bool TypeMismatch { get; }

        /// <summary>The value kinds a declared field accepts.</summary>
        [Flags]
        private enum KindMask
        {
            None = 0,
            Text = 1,
            Number = 2,
            Boolean = 4,
            Array = 8,
            Object = 16
        }

        private static readonly IReadOnlyDictionary<FieldType, KindMask> ScalarKinds =
            new Dictionary<FieldType, KindMask>
            {
                { FieldType.Json, KindMask.Text | KindMask.Number | KindMask.Boolean | KindMask.Array | KindMask.Object },
                { FieldType.String, KindMask.Text },
                { FieldType.DateTimeUtc, KindMask.Text },
                { FieldType.Binary, KindMask.Text },
                { FieldType.Integer, KindMask.Number },
                { FieldType.Decimal, KindMask.Number },
                { FieldType.Boolean, KindMask.Boolean }
            };

        private bool MatchesDeclaredShape()
        {
            return (ObservedKinds() & ~AllowedKinds()) == 0;
        }

        private KindMask AllowedKinds()
        {
            if (IsArray) { return KindMask.Array; }
            if (!ScalarKinds.TryGetValue(DeclaredType, out KindMask allowed))
            {
                throw new InvalidOperationException("The declared field type '" + DeclaredType + "' has no value kind rule.");
            }

            return allowed;
        }

        private KindMask ObservedKinds()
        {
            KindMask observed = KindMask.None;
            if (Text > 0) { observed |= KindMask.Text; }
            if (Number > 0) { observed |= KindMask.Number; }
            if (Boolean > 0) { observed |= KindMask.Boolean; }
            if (Array > 0) { observed |= KindMask.Array; }
            if (Object > 0) { observed |= KindMask.Object; }
            return observed;
        }
    }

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

    /// <summary>Reads a bounded sample of a source and reports counts only.</summary>
    public static class SchemaSampler
    {
        /// <summary>The largest record bound a caller may ask for.</summary>
        public const int MaximumRecordBound = 1000000;

        /// <summary>
        /// Reads at most <paramref name="maxRecords"/> source records and counts missing, null and empty values per declared
        /// field of one object. No value is stored or logged. The caller supplies the timeout through
        /// <paramref name="cancellationToken"/>.
        /// </summary>
        /// <param name="source">Source adapter.</param>
        /// <param name="profile">The profile that owns the sampled object.</param>
        /// <param name="objectName">The object whose fields are sampled.</param>
        /// <param name="maxRecords">Read bound from 1 to <see cref="MaximumRecordBound"/>.</param>
        /// <param name="cancellationToken">Cancellation token with the caller's timeout.</param>
        /// <returns>Counts only.</returns>
        public static async Task<SchemaSample> SampleAsync(ISourceAdapter source, SchemaProfile profile, string objectName, int maxRecords, CancellationToken cancellationToken)
        {
            if (source == null) { throw new ArgumentNullException(nameof(source)); }
            if (profile == null) { throw new ArgumentNullException(nameof(profile)); }
            if (maxRecords < 1 || maxRecords > MaximumRecordBound) { throw new ArgumentOutOfRangeException(nameof(maxRecords), "The record bound must be from 1 to " + MaximumRecordBound + "."); }

            SchemaObjectProfile sampledObject = profile.RequireObject(objectName);
            List<FieldCounter> counters = new List<FieldCounter>(sampledObject.Fields.Count);
            for (int f = 0; f < sampledObject.Fields.Count; f++)
            {
                counters.Add(new FieldCounter(sampledObject.Name + "." + sampledObject.Fields[f].Name, sampledObject.Fields[f], sampledObject.IdentifierCaseInsensitive));
            }

            int sampled = 0;
            bool reachedLimit = false;
            await foreach (SourceRecord record in source.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                cancellationToken.ThrowIfCancellationRequested();
                for (int c = 0; c < counters.Count; c++) { counters[c].Count(record.Data); }
                sampled++;
                if (sampled == maxRecords)
                {
                    reachedLimit = true;
                    break;
                }
            }

            List<FieldSample> fields = new List<FieldSample>(counters.Count);
            for (int i = 0; i < counters.Count; i++) { fields.Add(counters[i].Build()); }

            return new SchemaSample(profile.Fingerprint(), maxRecords, sampled, reachedLimit, fields);
        }

        private sealed class FieldCounter
        {
            private readonly StringComparison nameComparison;
            private readonly FieldProfile field;
            private readonly string path;
            private readonly string[] segments;
            private long array;
            private long boolean;
            private long empty;
            private long missing;
            private long nullCount;
            private long number;
            private long objects;
            private long observed;
            private long text;

            internal FieldCounter(string path, FieldProfile field, bool objectCaseInsensitive)
            {
                this.field = field;
                nameComparison = objectCaseInsensitive || field.IdentifierCaseInsensitive ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
                this.path = path;
                segments = new[] { field.Name };
            }

            internal void Count(JsonObject data)
            {
                JsonNode? value = ReadPath(data, segments, nameComparison);
                if (value == null)
                {
                    if (HasPath(data, segments, nameComparison)) { nullCount++; }
                    else { missing++; }
                    return;
                }

                if (IsEmpty(value)) { empty++; }
                observed++;
                CountKind(value.GetValueKind());
            }

            internal FieldSample Build()
            {
                return new FieldSample(path, missing, nullCount, empty, observed, new FieldValueKindCounts(field.Type, field.IsArray, text, number, boolean, array, objects));
            }

            private static JsonNode? ReadPath(JsonObject data, string[] segments, StringComparison nameComparison)
            {
                JsonNode? current = data;
                for (int i = 0; i < segments.Length; i++)
                {
                    JsonObject? obj = current as JsonObject;
                    if (obj == null) { return null; }
                    if (!TryFindProperty(obj, segments[i], nameComparison, out current)) { return null; }
                    if (current == null) { return null; }
                }

                return current;
            }

            private static bool HasPath(JsonObject data, string[] segments, StringComparison nameComparison)
            {
                JsonNode? current = data;
                for (int i = 0; i < segments.Length; i++)
                {
                    JsonObject? obj = current as JsonObject;
                    if (obj == null) { return false; }
                    if (!TryFindProperty(obj, segments[i], nameComparison, out current)) { return false; }
                }

                return true;
            }

            /// <summary>Finds a property by name under the profile's case rule. An exact-case match wins over a case-folded one.</summary>
            private static bool TryFindProperty(JsonObject obj, string name, StringComparison nameComparison, out JsonNode? value)
            {
                if (obj.TryGetPropertyValue(name, out value)) { return true; }
                if (nameComparison == StringComparison.Ordinal) { return false; }
                KeyValuePair<string, JsonNode?>[] matches = obj.Where(candidate => string.Equals(candidate.Key, name, nameComparison)).Take(1).ToArray();
                if (matches.Length == 0)
                {
                    value = null;
                    return false;
                }

                value = matches[0].Value;
                return true;
            }

            private static bool IsEmpty(JsonNode value)
            {
                JsonValue? jsonValue = value as JsonValue;
                if (jsonValue != null && jsonValue.TryGetValue<string>(out string? text)) { return text.Length == 0; }
                JsonArray? array = value as JsonArray;
                if (array != null) { return array.Count == 0; }
                JsonObject? obj = value as JsonObject;
                if (obj != null) { return obj.Count == 0; }
                return false;
            }

            private void CountKind(JsonValueKind kind)
            {
                switch (kind)
                {
                    case JsonValueKind.String: text++; return;
                    case JsonValueKind.Number: number++; return;
                    case JsonValueKind.True:
                    case JsonValueKind.False: boolean++; return;
                    case JsonValueKind.Array: array++; return;
                    case JsonValueKind.Object: objects++; return;
                    default: throw new InvalidOperationException("The sampled value of '" + path + "' has the JSON kind '" + kind + "', which has no count.");
                }
            }
        }
    }
}
