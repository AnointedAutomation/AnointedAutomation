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
