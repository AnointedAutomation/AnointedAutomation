// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using AnointedAutomation.Repository.Mongo;
using MongoDB.Bson;
using MongoDB.Driver;

namespace AnointedAutomation.ETL
{
    /// <summary>Reads MongoDB documents as MigrationRecords using the shared IMongoHelper stream.</summary>
    public sealed class MongoRecordSource : IRecordSource
    {
        private readonly int _batchSize;
        private readonly string _collectionName;
        private readonly FilterDefinition<BsonDocument> _filter;
        private readonly IMongoHelper _helper;
        private readonly string _keyField;

        /// <summary>Creates source.</summary>
        public MongoRecordSource(IMongoHelper helper, string collectionName, FilterDefinition<BsonDocument>? filter, string keyField, int batchSize = 500)
        {
            _helper = helper ?? throw new ArgumentNullException(nameof(helper));
            if (string.IsNullOrWhiteSpace(collectionName)) { throw new ArgumentException("collectionName is required.", nameof(collectionName)); }
            if (filter == null) { _filter = Builders<BsonDocument>.Filter.Empty; } else { _filter = filter; }
            if (string.IsNullOrWhiteSpace(keyField)) { throw new ArgumentException("keyField is required.", nameof(keyField)); }
            if (batchSize < 1) { throw new ArgumentOutOfRangeException(nameof(batchSize)); }
            _collectionName = collectionName;
            _keyField = keyField;
            _batchSize = batchSize;
        }

        /// <summary>Capabilities.</summary>
        public AdapterCapabilities Capabilities { get; } = new AdapterCapabilities(canRead: true, canWrite: false, supportsDryRun: true, supportsResumeByKey: true, supportsTransactions: false, supportsUpsert: false);

        /// <summary>Disposes.</summary>
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        /// <summary>Streams documents.</summary>
        public async IAsyncEnumerable<MigrationRecord> ReadAsync([EnumeratorCancellation] CancellationToken cancellationToken)
        {
            SortDefinition<BsonDocument> sort = Builders<BsonDocument>.Sort.Ascending(_keyField);
            await foreach (BsonDocument doc in _helper.StreamAsync<BsonDocument>(_collectionName, _filter, sort, _batchSize, cancellationToken).ConfigureAwait(false))
            {
                cancellationToken.ThrowIfCancellationRequested();
                yield return ToRecord(doc);
            }
        }

        internal static FieldValue FromBsonValue(BsonValue value)
        {
            if (value.IsBsonNull) { return FieldValue.Null(); }
            FieldValue? simple = FromSimpleType(value);
            if (simple != null) { return simple; }
            if (value.BsonType == BsonType.DateTime) { return FieldValue.FromDateTimeOffset(new DateTimeOffset(DateTime.SpecifyKind(value.ToUniversalTime(), DateTimeKind.Utc))); }
            if (value.BsonType == BsonType.ObjectId) { return FieldValue.FromObjectId(value.AsObjectId.ToString()); }
            if (value.BsonType == BsonType.Binary) { return FieldValue.FromBinary(value.AsBsonBinaryData.Bytes); }
            if (IsDocumentOrArray(value)) { return FromDocumentOrArray(value); }
            return FromFallback(value);
        }

        internal static BsonValue ToBsonValue(FieldValue value)
        {
            return value.Kind switch
            {
                FieldValueKind.Absent => BsonNull.Value,
                FieldValueKind.Null => BsonNull.Value,
                FieldValueKind.String => new BsonString((string)value.Value!),
                FieldValueKind.Boolean => new BsonBoolean((bool)value.Value!),
                FieldValueKind.Int64 => new BsonInt64((long)value.Value!),
                FieldValueKind.Decimal => new BsonDecimal128((decimal)value.Value!),
                FieldValueKind.Double => new BsonDouble((double)value.Value!),
                FieldValueKind.DateTimeOffset => new BsonDateTime(((DateTimeOffset)value.Value!).UtcDateTime),
                FieldValueKind.Binary => new BsonBinaryData((byte[])value.Value!),
                FieldValueKind.ObjectId => new BsonObjectId(ObjectId.Parse((string)value.Value!)),
                FieldValueKind.Json => ToBsonNode((JsonNode)value.Value!),
                _ => throw new InvalidOperationException("Unsupported value kind: " + value.Kind + ".")
            };
        }

        private static FieldValue FromDocumentOrArray(BsonValue value)
        {
            JsonNode? node = JsonNode.Parse(value.ToJson());
            if (node == null) { throw new FormatException("Mongo JSON value could not be parsed."); }
            return FieldValue.FromJson(node);
        }

        private static FieldValue FromFallback(BsonValue value)
        {
            string? text = value.ToString();
            if (text == null) { throw new FormatException("Mongo value could not be converted to string."); }
            return FieldValue.FromString(text);
        }

        private static FieldValue? FromSimpleType(BsonValue value)
        {
            if (value.BsonType == BsonType.String) { return FieldValue.FromString(value.AsString); }
            if (value.BsonType == BsonType.Boolean) { return FieldValue.FromBoolean(value.AsBoolean); }
            if (value.BsonType == BsonType.Int32) { return FieldValue.FromInt64(value.AsInt32); }
            if (value.BsonType == BsonType.Int64) { return FieldValue.FromInt64(value.AsInt64); }
            if (value.BsonType == BsonType.Decimal128) { return FieldValue.FromDecimal(Decimal128.ToDecimal(value.AsDecimal128)); }
            if (value.BsonType == BsonType.Double) { return FieldValue.FromDouble(value.AsDouble); }
            return null;
        }

        private static bool IsDocumentOrArray(BsonValue value) => value.BsonType == BsonType.Document || value.BsonType == BsonType.Array;

        private static string KeyToString(FieldValue value)
        {
            if (value.Kind == FieldValueKind.Null || value.Kind == FieldValueKind.Absent) { throw new FormatException("Mongo key is null/absent."); }
            return value.Kind switch
            {
                FieldValueKind.String => (string)value.Value!,
                FieldValueKind.Int64 => ((long)value.Value!).ToString(CultureInfo.InvariantCulture),
                FieldValueKind.Decimal => ((decimal)value.Value!).ToString(CultureInfo.InvariantCulture),
                FieldValueKind.Double => ((double)value.Value!).ToString("R", CultureInfo.InvariantCulture),
                FieldValueKind.ObjectId => (string)value.Value!,
                _ => value.ToString()
            };
        }

        private static BsonArray ToBsonArray(JsonArray array)
        {
            BsonArray values = new BsonArray();
            foreach (JsonNode? item in array)
            {
                values.Add(ToBsonNode(item));
            }
            return values;
        }

        private static BsonValue ToBsonNode(JsonNode? node)
        {
            if (node == null) { return BsonNull.Value; }
            if (node is JsonObject obj) { return ToBsonObject(obj); }
            if (node is JsonArray array) { return ToBsonArray(array); }
            if (node is JsonValue scalar) { return ToBsonScalar(scalar); }
            throw new FormatException("Unsupported JSON value in Mongo document.");
        }

        private static BsonDocument ToBsonObject(JsonObject obj)
        {
            BsonDocument doc = new BsonDocument();
            foreach (KeyValuePair<string, JsonNode?> pair in obj)
            {
                doc[pair.Key] = ToBsonNode(pair.Value);
            }
            return doc;
        }

        private static BsonValue ToBsonScalar(JsonValue scalar)
        {
            if (scalar.TryGetValue<bool>(out bool b)) { return new BsonBoolean(b); }
            if (scalar.TryGetValue<long>(out long l)) { return new BsonInt64(l); }
            if (scalar.TryGetValue<decimal>(out decimal d)) { return new BsonDecimal128(d); }
            if (scalar.TryGetValue<double>(out double dbl)) { return new BsonDouble(dbl); }
            if (scalar.TryGetValue<string>(out string? s))
            {
                if (s == null) { throw new FormatException("JSON scalar string was null in Mongo document."); }
                return new BsonString(s);
            }
            throw new FormatException("Unsupported JSON value in Mongo document.");
        }

        private MigrationRecord ToRecord(BsonDocument doc)
        {
            Dictionary<string, FieldValue> fields = new Dictionary<string, FieldValue>(StringComparer.Ordinal);
            foreach (BsonElement element in doc.Elements)
            {
                fields[element.Name] = FromBsonValue(element.Value);
            }
            if (!fields.TryGetValue(_keyField, out FieldValue? keyValue)) { throw new FormatException("Mongo document missing key field '" + _keyField + "'."); }
            string key = KeyToString(keyValue);
            return new MigrationRecord(key, fields, 0);
        }
    }

    /// <summary>Writes MigrationRecords to MongoDB using IMongoHelper bulk upserts.</summary>
    public sealed class MongoRecordTarget : IRecordTarget
    {
        private readonly int _batchSize;
        private readonly string _collectionName;
        private readonly IMongoHelper _helper;
        private readonly string _keyField;

        /// <summary>Creates target.</summary>
        public MongoRecordTarget(IMongoHelper helper, string collectionName, string keyField, int batchSize = 500)
        {
            _helper = helper ?? throw new ArgumentNullException(nameof(helper));
            if (string.IsNullOrWhiteSpace(collectionName)) { throw new ArgumentException("collectionName is required.", nameof(collectionName)); }
            if (string.IsNullOrWhiteSpace(keyField)) { throw new ArgumentException("keyField is required.", nameof(keyField)); }
            if (batchSize < 1) { throw new ArgumentOutOfRangeException(nameof(batchSize)); }
            _collectionName = collectionName;
            _keyField = keyField;
            _batchSize = batchSize;
        }

        /// <summary>Capabilities.</summary>
        public AdapterCapabilities Capabilities { get; } = new AdapterCapabilities(canRead: false, canWrite: true, supportsDryRun: true, supportsResumeByKey: true, supportsTransactions: false, supportsUpsert: true);

        /// <summary>Aborts.</summary>
        public Task AbortAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        /// <summary>Commits/finalizes.</summary>
        public Task CompleteAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        /// <summary>Disposes.</summary>
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        /// <summary>No-op.</summary>
        public Task PrepareAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        /// <summary>Writes batch with upsert by key.</summary>
        public async Task<IReadOnlyList<RecordOutcome>> WriteBatchAsync(IReadOnlyList<MigrationRecord> batch, bool dryRun, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(batch);
            List<RecordOutcome> outcomes = new List<RecordOutcome>(batch.Count);
            if (dryRun)
            {
                foreach (MigrationRecord record in batch)
                {
                    RecordOutcome? invalid = RecordSupport.MissingKey(record, _keyField);
                    if (invalid != null) { outcomes.Add(invalid); } else { outcomes.Add(RecordSupport.WouldWrite(record)); }
                }
                return outcomes;
            }

            List<WriteModel<BsonDocument>> models = new List<WriteModel<BsonDocument>>(batch.Count);
            List<int> modelToRow = new List<int>(batch.Count);
            BuildModels(batch, outcomes, models, modelToRow);

            if (models.Count > 0)
            {
                await ExecuteModelsAsync(batch, outcomes, models, modelToRow, cancellationToken).ConfigureAwait(false);
            }

            for (int i = 0; i < outcomes.Count; i++)
            {
                if (outcomes[i].Kind == RecordOutcomeKind.Unknown)
                {
                    outcomes[i] = RecordSupport.UnknownOutcome(batch[i], "No write result.");
                }
            }
            return outcomes;
        }

        private static void ApplyBulkFailure(IReadOnlyList<MigrationRecord> batch, List<RecordOutcome> outcomes, List<int> modelToRow, int offset, int count, BulkWriteFailedException failure)
        {
            HashSet<int> failed = new HashSet<int>(failure.Failures.Where(item => item.Index >= 0 && item.Index < count).Select(item => item.Index));
            bool writeConcern = failure.Failures.Any(item => item.Index < 0 || item.Index >= count);
            for (int j = 0; j < count; j++)
            {
                int rowIndex = modelToRow[offset + j];
                if (failed.Contains(j))
                {
                    outcomes[rowIndex] = new RecordOutcome(batch[rowIndex].SourceKey, RecordOutcomeKind.Failed, batch[rowIndex].SourceKey, "Mongo write error; see failure list.");
                }
                else
                {
                    outcomes[rowIndex] = writeConcern
                        ? RecordSupport.UnknownOutcome(batch[rowIndex], "Mongo write concern failure; outcome unknown.")
                        : new RecordOutcome(batch[rowIndex].SourceKey, RecordOutcomeKind.Written, batch[rowIndex].SourceKey, null);
                }
            }
        }

        private void BuildModels(IReadOnlyList<MigrationRecord> batch, List<RecordOutcome> outcomes, List<WriteModel<BsonDocument>> models, List<int> modelToRow)
        {
            for (int i = 0; i < batch.Count; i++)
            {
                MigrationRecord record = batch[i];
                RecordOutcome? invalid = RecordSupport.MissingKey(record, _keyField);
                if (invalid != null)
                {
                    outcomes.Add(invalid);
                    continue;
                }
                BsonDocument doc = new BsonDocument();
                foreach (KeyValuePair<string, FieldValue> pair in record.Fields)
                {
                    if (pair.Value.Kind == FieldValueKind.Absent) { continue; }
                    doc[pair.Key] = MongoRecordSource.ToBsonValue(pair.Value);
                }
                if (!doc.Contains(_keyField))
                {
                    outcomes.Add(new RecordOutcome(record.SourceKey, RecordOutcomeKind.Quarantined, null, "Missing key field."));
                    continue;
                }
                FilterDefinition<BsonDocument> filter = Builders<BsonDocument>.Filter.Eq(_keyField, doc[_keyField]);
                models.Add(new ReplaceOneModel<BsonDocument>(filter, doc) { IsUpsert = true });
                modelToRow.Add(i);
                outcomes.Add(new RecordOutcome(record.SourceKey, RecordOutcomeKind.Unknown, record.SourceKey, null));
            }
        }

        private async Task ExecuteModelsAsync(IReadOnlyList<MigrationRecord> batch, List<RecordOutcome> outcomes, List<WriteModel<BsonDocument>> models, List<int> modelToRow, CancellationToken cancellationToken)
        {
            for (int offset = 0; offset < models.Count; offset += _batchSize)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int count = Math.Min(_batchSize, models.Count - offset);
                List<WriteModel<BsonDocument>> slice = models.GetRange(offset, count);
                try
                {
                    await _helper.BulkWriteAsync<BsonDocument>(_collectionName, slice, false).ConfigureAwait(false);
                    MarkWritten(batch, outcomes, modelToRow, offset, count);
                }
                catch (BulkWriteFailedException ex)
                {
                    LogMessage.Warning("MongoRecordTarget.WriteBatchAsync partial bulk write failure; mapping per-row outcomes. targetCollection=" + _collectionName + " batchKeys=" + RecordSupport.BatchRange(batch), ex);
                    ApplyBulkFailure(batch, outcomes, modelToRow, offset, count, ex);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    LogMessage.Error("MongoRecordTarget.WriteBatchAsync failed; unresolved rows marked unknown. targetCollection=" + _collectionName + " batchKeys=" + RecordSupport.BatchRange(batch), ex);
                    MarkUnknown(batch, outcomes, modelToRow, offset, models.Count - offset);
                    return;
                }
            }
        }

        private static void MarkUnknown(IReadOnlyList<MigrationRecord> batch, List<RecordOutcome> outcomes, List<int> modelToRow, int offset, int count)
        {
            for (int j = offset; j < offset + count; j++)
            {
                int rowIndex = modelToRow[j];
                outcomes[rowIndex] = RecordSupport.UnknownOutcome(batch[rowIndex], "Mongo write exception; outcome unknown.");
            }
        }

        private static void MarkWritten(IReadOnlyList<MigrationRecord> batch, List<RecordOutcome> outcomes, List<int> modelToRow, int offset, int count)
        {
            for (int j = 0; j < count; j++)
            {
                int rowIndex = modelToRow[offset + j];
                outcomes[rowIndex] = new RecordOutcome(batch[rowIndex].SourceKey, RecordOutcomeKind.Written, batch[rowIndex].SourceKey, null);
            }
        }
    }
}
