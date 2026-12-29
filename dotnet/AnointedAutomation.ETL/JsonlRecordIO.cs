// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.ETL
{
    /// <summary>Reads JSON Lines (one JSON object per line) as MigrationRecords.</summary>
    public sealed class JsonlRecordSource : IRecordSource
    {
        private readonly bool _leaveOpen;
        private readonly string _keyField;
        private readonly TextReader _reader;
        private bool _consumed;

        /// <summary>Creates source.</summary>
        public JsonlRecordSource(TextReader reader, string keyField, bool leaveOpen = false)
        {
            _reader = reader ?? throw new ArgumentNullException(nameof(reader));
            if (string.IsNullOrWhiteSpace(keyField)) { throw new ArgumentException("keyField is required.", nameof(keyField)); }
            _keyField = keyField;
            _leaveOpen = leaveOpen;
        }

        /// <summary>Capabilities.</summary>
        public AdapterCapabilities Capabilities { get; } = new AdapterCapabilities(true, false, true, true, false, false);

        /// <summary>Disposes.</summary>
        public ValueTask DisposeAsync()
        {
            if (!_leaveOpen) { _reader.Dispose(); }
            return ValueTask.CompletedTask;
        }

        /// <summary>Reads records.</summary>
        public async IAsyncEnumerable<MigrationRecord> ReadAsync([EnumeratorCancellation] CancellationToken cancellationToken)
        {
            if (_consumed) { throw new InvalidOperationException("JSONL source can only be read once."); }
            _consumed = true;
            int lineNumber = 0;
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string? line = await _reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
                if (line == null) { yield break; }
                lineNumber++;
                if (line.Length == 0 || string.IsNullOrWhiteSpace(line)) { continue; }
                JsonNode? node;
                try
                {
                    node = JsonNode.Parse(line);
                }
                catch (JsonException ex)
                {
                    AnointedAutomation.Logging.LogMessage.Warning("JsonlRecordSource.ReadAsync invalid JSON at line " + lineNumber.ToString(CultureInfo.InvariantCulture) + ".", ex);
                    throw new FormatException("Invalid JSONL at line " + lineNumber.ToString(CultureInfo.InvariantCulture) + ": " + ex.Message, ex);
                }
                if (node is not JsonObject obj)
                {
                    throw new FormatException("JSONL line must be a JSON object at line " + lineNumber.ToString(CultureInfo.InvariantCulture) + ".");
                }
                Dictionary<string, FieldValue> fields = new Dictionary<string, FieldValue>(StringComparer.Ordinal);
                foreach (KeyValuePair<string, JsonNode?> prop in obj)
                {
                    fields[prop.Key] = FromJsonNode(prop.Value);
                }
                if (!fields.TryGetValue(_keyField, out FieldValue? keyValue)) { throw new FormatException("JSONL missing key field '" + _keyField + "' at line " + lineNumber.ToString(CultureInfo.InvariantCulture) + "."); }
                string key = KeyToString(keyValue, lineNumber);
                yield return new MigrationRecord(key, fields, lineNumber);
            }
        }

        internal static FieldValue FromJsonNode(JsonNode? node)
        {
            if (node == null) { return FieldValue.Null(); }
            if (node is JsonObject envelope && TryReadEnvelope(envelope, out FieldValue? typed))
            {
                return typed!;
            }
            if (node is JsonValue value)
            {
                FieldValue? scalar = FromScalar(value);
                if (scalar != null) { return scalar; }
            }
            return FieldValue.FromJson(node);
        }

        private static FieldValue? FromScalar(JsonValue value)
        {
            if (value.TryGetValue<bool>(out bool b)) { return FieldValue.FromBoolean(b); }
            if (value.TryGetValue<string>(out string? s)) { if (s == null) { throw new FormatException("JSON string value was null."); } return FieldValue.FromString(s); }
            if (value.TryGetValue<long>(out long l)) { return FieldValue.FromInt64(l); }
            if (value.TryGetValue<decimal>(out decimal d)) { return FieldValue.FromDecimal(d); }
            if (value.TryGetValue<double>(out double dbl)) { return FieldValue.FromDouble(dbl); }
            return null;
        }

        private static string KeyToString(FieldValue value, int line)
        {
            if (value.Kind == FieldValueKind.Null || value.Kind == FieldValueKind.Absent)
            {
                throw new FormatException("JSONL key is null/absent at line " + line.ToString(CultureInfo.InvariantCulture) + ".");
            }
            string text = value.Kind switch
            {
                FieldValueKind.String => (string)value.Value!,
                FieldValueKind.Int64 => ((long)value.Value!).ToString(CultureInfo.InvariantCulture),
                FieldValueKind.Decimal => ((decimal)value.Value!).ToString(CultureInfo.InvariantCulture),
                FieldValueKind.Boolean => ((bool)value.Value!) ? "true" : "false",
                _ => throw new FormatException("JSONL key must be scalar at line " + line.ToString(CultureInfo.InvariantCulture) + ".")
            };
            if (string.IsNullOrEmpty(text)) { throw new FormatException("JSONL key is empty at line " + line.ToString(CultureInfo.InvariantCulture) + "."); }
            return text;
        }

        private static bool TryReadEnvelope(JsonObject envelope, out FieldValue? value)
        {
            value = null;
            if (envelope.Count != 2 || !envelope.TryGetPropertyValue("$etlType", out JsonNode? kindNode) || !envelope.TryGetPropertyValue("$value", out JsonNode? rawNode))
            {
                return false;
            }
            if (kindNode is not JsonValue kindValue || !kindValue.TryGetValue<string>(out string? kind) || kind == null)
            {
                return false;
            }
            string? text = rawNode is JsonValue rawValue && rawValue.TryGetValue<string>(out string? s) ? s : null;
            if (text == null) { throw new FormatException("JSONL typed envelope is missing its string value."); }
            value = kind switch
            {
                "DateTimeOffset" => FieldValue.FromDateTimeOffset(DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)),
                "Binary" => FieldValue.FromBinary(Convert.FromBase64String(text)),
                "ObjectId" => FieldValue.FromObjectId(text),
                "Double" => FieldValue.FromDouble(double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture)),
                _ => throw new FormatException("JSONL typed envelope has unknown kind '" + kind + "'."),
            };
            return true;
        }
    }

    /// <summary>Writes MigrationRecords as JSONL atomically.</summary>
    public sealed class JsonlRecordTarget : IRecordTarget
    {
        private readonly AtomicTextFile _file;
        private readonly string _keyField;

        /// <summary>Creates target.</summary>
        public JsonlRecordTarget(string path, string keyField)
        {
            if (string.IsNullOrWhiteSpace(path)) { throw new ArgumentException("path is required.", nameof(path)); }
            if (string.IsNullOrWhiteSpace(keyField)) { throw new ArgumentException("keyField is required.", nameof(keyField)); }
            _file = new AtomicTextFile(Path.GetFullPath(path), new UTF8Encoding(false));
            _keyField = keyField;
        }

        /// <summary>Capabilities.</summary>
        public AdapterCapabilities Capabilities { get; } = new AdapterCapabilities(false, true, true, true, false, false);

        /// <summary>Aborts.</summary>
        public Task AbortAsync(CancellationToken cancellationToken)
        {
            return _file.AbortAsync(cancellationToken);
        }

        /// <summary>Commits temp file.</summary>
        public Task CompleteAsync(CancellationToken cancellationToken)
        {
            return _file.CompleteAsync(cancellationToken);
        }

        /// <summary>Disposes.</summary>
        public ValueTask DisposeAsync()
        {
            return _file.DisposeAsync();
        }

        /// <summary>Prepares temp file.</summary>
        public Task PrepareAsync(CancellationToken cancellationToken)
        {
            return _file.PrepareAsync(cancellationToken);
        }

        /// <summary>Writes batch.</summary>
        public async Task<IReadOnlyList<RecordOutcome>> WriteBatchAsync(IReadOnlyList<MigrationRecord> batch, bool dryRun, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(batch);
            List<RecordOutcome> outcomes = new List<RecordOutcome>(batch.Count);
            foreach (MigrationRecord record in batch)
            {
                cancellationToken.ThrowIfCancellationRequested();
                RecordOutcome? missingKey = RecordSupport.MissingKey(record, _keyField);
                if (missingKey != null)
                {
                    outcomes.Add(missingKey);
                    continue;
                }
                if (dryRun)
                {
                    outcomes.Add(RecordSupport.WouldWrite(record));
                    continue;
                }
                JsonObject obj = new JsonObject();
                foreach (KeyValuePair<string, FieldValue> pair in record.Fields)
                {
                    if (pair.Value.Kind == FieldValueKind.Absent) { continue; }
                    obj[pair.Key] = ToJsonNode(pair.Value);
                }
                await _file.Writer.WriteLineAsync(obj.ToJsonString()).ConfigureAwait(false);
                outcomes.Add(new RecordOutcome(record.SourceKey, RecordOutcomeKind.Written, record.SourceKey, null));
            }
            if (!dryRun) { await _file.FlushAsync(cancellationToken).ConfigureAwait(false); }
            return outcomes;
        }

        internal static JsonNode? ToJsonNode(FieldValue value)
        {
            return value.Kind switch
            {
                FieldValueKind.Absent => null,
                FieldValueKind.Null => null,
                FieldValueKind.String => JsonValue.Create((string)value.Value!),
                FieldValueKind.Boolean => JsonValue.Create((bool)value.Value!),
                FieldValueKind.Int64 => JsonValue.Create((long)value.Value!),
                FieldValueKind.Decimal => JsonValue.Create((decimal)value.Value!),
                FieldValueKind.Double => Envelope("Double", ((double)value.Value!).ToString("R", CultureInfo.InvariantCulture)),
                FieldValueKind.DateTimeOffset => Envelope("DateTimeOffset", ((DateTimeOffset)value.Value!).ToString("o", CultureInfo.InvariantCulture)),
                FieldValueKind.Binary => Envelope("Binary", Convert.ToBase64String((byte[])value.Value!)),
                FieldValueKind.ObjectId => Envelope("ObjectId", (string)value.Value!),
                FieldValueKind.Json => ((JsonNode)value.Value!).DeepClone(),
                _ => throw new InvalidOperationException("Unsupported value kind: " + value.Kind + ".")
            };
        }

        private static JsonObject Envelope(string kind, string value)
        {
            return new JsonObject
            {
                ["$etlType"] = kind,
                ["$value"] = value,
            };
        }
    }
}
