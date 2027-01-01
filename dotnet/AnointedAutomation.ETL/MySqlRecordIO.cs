// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using AnointedAutomation.Repository.MySql;
using Microsoft.EntityFrameworkCore;

namespace AnointedAutomation.ETL
{
    /// <summary>Safe identifier validation for MySQL names (schema/table/column). No arbitrary SQL.</summary>
    internal static class MySqlIdentifier
    {
        private static readonly Regex Allowed = new Regex("^[A-Za-z0-9_]+$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

        internal static string Quote(string identifier, string paramName)
        {
            if (string.IsNullOrWhiteSpace(identifier)) { throw new ArgumentException("Identifier is required.", paramName); }
            if (identifier.Length > 64) { throw new ArgumentException("Identifier is too long.", paramName); }
            if (!Allowed.IsMatch(identifier)) { throw new ArgumentException("Identifier contains unsupported characters.", paramName); }
            return "`" + identifier + "`";
        }

        internal static string QuoteQualified(string? schema, string table)
        {
            string t = Quote(table, nameof(table));
            if (string.IsNullOrWhiteSpace(schema)) { return t; }
            string schemaName = schema ?? throw new ArgumentException("Schema is required.", nameof(schema));
            return Quote(schemaName, nameof(schema)) + "." + t;
        }
    }

    /// <summary>Reads rows from an existing MySQL table using keyset paging through IMySqlHelper's DbContext connection.</summary>
    public sealed class MySqlRecordSource : IRecordSource
    {
        private readonly int _pageSize;
        private readonly IReadOnlyList<string> _columns;
        private readonly IReadOnlyList<string> _columnsSql;
        private readonly IMySqlHelper _helper;
        private readonly string _keyColumn;
        private readonly string _keyColumnSql;
        private readonly string _tableSql;

        /// <summary>Creates source.</summary>
        public MySqlRecordSource(IMySqlHelper helper, string? schema, string table, IReadOnlyList<string> columns, string keyColumn, int pageSize = 500)
        {
            _helper = helper ?? throw new ArgumentNullException(nameof(helper));
            _tableSql = MySqlIdentifier.QuoteQualified(schema, table);
            if (string.IsNullOrWhiteSpace(keyColumn)) { throw new ArgumentException("keyColumn is required.", nameof(keyColumn)); }
            _keyColumn = keyColumn;
            _keyColumnSql = MySqlIdentifier.Quote(keyColumn, nameof(keyColumn));
            _columns = columns ?? throw new ArgumentNullException(nameof(columns));
            if (_columns.Count == 0) { throw new ArgumentException("columns must not be empty.", nameof(columns)); }
            List<string> cols = new List<string>(_columns.Count);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string col in _columns)
            {
                if (!seen.Add(col)) { throw new ArgumentException("Duplicate column '" + col + "'.", nameof(columns)); }
                cols.Add(MySqlIdentifier.Quote(col, nameof(columns)));
            }
            if (!seen.Contains(keyColumn)) { throw new ArgumentException("Columns must include key column.", nameof(keyColumn)); }
            _columnsSql = cols;
            if (pageSize < 1) { throw new ArgumentOutOfRangeException(nameof(pageSize)); }
            _pageSize = pageSize;
        }

        /// <summary>Capabilities.</summary>
        public AdapterCapabilities Capabilities { get; } = new AdapterCapabilities(true, false, true, true, false, false);

        /// <summary>Disposes.</summary>
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        /// <summary>Streams rows ordered by key.</summary>
        public async IAsyncEnumerable<MigrationRecord> ReadAsync([EnumeratorCancellation] CancellationToken cancellationToken)
        {
            DbContext context = _helper.Database;
            DbConnection connection = context.Database.GetDbConnection();
            bool openedHere = connection.State != ConnectionState.Open;
            if (openedHere) { await connection.OpenAsync(cancellationToken).ConfigureAwait(false); }
            try
            {
                object? lastKey = null;
                bool hasLast = false;
                while (true)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    PageReadResult page = await ReadPageAsync(connection, hasLast, lastKey, cancellationToken).ConfigureAwait(false);
                    foreach (MigrationRecord record in page.Records)
                    {
                        yield return record;
                    }
                    if (!page.HasMore)
                    {
                        yield break;
                    }
                    hasLast = true;
                    lastKey = page.LastKey;
                }
            }
            finally
            {
                if (openedHere) { await connection.CloseAsync().ConfigureAwait(false); }
            }
        }

        private async Task<PageReadResult> ReadPageAsync(DbConnection connection, bool hasLast, object? lastKey, CancellationToken cancellationToken)
        {
            string sql = "SELECT " + string.Join(", ", _columnsSql) + " FROM " + _tableSql;
            if (hasLast) { sql += " WHERE " + _keyColumnSql + " > @after"; }
            sql += " ORDER BY " + _keyColumnSql + " LIMIT @limit;";
            using DbCommand cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            if (hasLast)
            {
                if (lastKey == null) { throw new InvalidOperationException("Missing paging key."); }
                DbParameter after = cmd.CreateParameter();
                after.ParameterName = "@after";
                after.Value = lastKey;
                cmd.Parameters.Add(after);
            }
            DbParameter limit = cmd.CreateParameter();
            limit.ParameterName = "@limit";
            limit.Value = _pageSize;
            cmd.Parameters.Add(limit);
            await using DbDataReader reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            List<MigrationRecord> records = new List<MigrationRecord>();
            object? nextLastKey = lastKey;
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                MigrationRecord record = ReadRecord(reader);
                records.Add(record);
                nextLastKey = MySqlValueCodec.ToDbParameterValue(record.Fields[_keyColumn]);
            }
            return new PageReadResult(records, records.Count >= _pageSize, nextLastKey);
        }

        private MigrationRecord ReadRecord(DbDataReader reader)
        {
            Dictionary<string, FieldValue> fields = new Dictionary<string, FieldValue>(StringComparer.Ordinal);
            for (int i = 0; i < _columns.Count; i++)
            {
                object raw = reader.GetValue(i);
                fields[_columns[i]] = MySqlValueCodec.FromDbValue(raw);
            }
            if (!fields.TryGetValue(_keyColumn, out FieldValue? keyValue) || keyValue.Kind == FieldValueKind.Null || keyValue.Kind == FieldValueKind.Absent)
            {
                throw new FormatException("MySQL row missing key column.");
            }
            return new MigrationRecord(MySqlValueCodec.KeyToString(keyValue), fields, 0);
        }

        private sealed class PageReadResult
        {
            internal PageReadResult(List<MigrationRecord> records, bool hasMore, object? lastKey)
            {
                Records = records;
                HasMore = hasMore;
                LastKey = lastKey;
            }

            internal bool HasMore { get; }
            internal object? LastKey { get; }
            internal List<MigrationRecord> Records { get; }
        }
    }

    /// <summary>Value conversion for MySQL adapter.</summary>
    internal static class MySqlValueCodec
    {
        internal static FieldValue FromDbValue(object raw)
        {
            if (raw == null || raw is DBNull) { return FieldValue.Null(); }
            FieldValue? scalar = FromScalar(raw);
            if (scalar != null) { return scalar; }
            FieldValue? integral = FromIntegral(raw);
            if (integral != null) { return integral; }
            FieldValue? temporal = FromTemporal(raw);
            if (temporal != null) { return temporal; }
            if (raw is byte[] bytes) { return FieldValue.FromBinary(bytes); }
            if (raw is Guid g) { return FieldValue.FromString(g.ToString("D", CultureInfo.InvariantCulture)); }
            FieldValue fallback = FromFallback(raw);
            return fallback;
        }

        internal static string KeyToString(FieldValue value)
        {
            return value.Kind switch
            {
                FieldValueKind.String => (string)value.Value!,
                FieldValueKind.Int64 => ((long)value.Value!).ToString(CultureInfo.InvariantCulture),
                FieldValueKind.Decimal => ((decimal)value.Value!).ToString(CultureInfo.InvariantCulture),
                FieldValueKind.Double => ((double)value.Value!).ToString("R", CultureInfo.InvariantCulture),
                _ => value.ToString()
            };
        }

        internal static object ToDbParameterValue(FieldValue value)
        {
            if (value.Kind == FieldValueKind.Null || value.Kind == FieldValueKind.Absent) { return DBNull.Value; }
            if (value.Kind == FieldValueKind.DateTimeOffset) { return ((DateTimeOffset)value.Value!).UtcDateTime; }
            if (value.Kind == FieldValueKind.Binary) { return (byte[])value.Value!; }
            if (value.Kind == FieldValueKind.Json) { return ((System.Text.Json.Nodes.JsonNode)value.Value!).ToJsonString(); }
            return ToDbScalarValue(value);
        }

        private static FieldValue FromFallback(object raw)
        {
            string? text = Convert.ToString(raw, CultureInfo.InvariantCulture);
            if (text == null) { throw new InvalidOperationException("Database value could not be converted to string."); }
            return FieldValue.FromString(text);
        }

        private static FieldValue? FromIntegral(object raw)
        {
            if (raw is byte by) { return FieldValue.FromInt64(by); }
            if (raw is sbyte sb) { return FieldValue.FromInt64(sb); }
            if (raw is short sh) { return FieldValue.FromInt64(sh); }
            if (raw is ushort us) { return FieldValue.FromInt64(us); }
            if (raw is int i) { return FieldValue.FromInt64(i); }
            if (raw is uint ui) { return FieldValue.FromInt64(ui); }
            if (raw is long l) { return FieldValue.FromInt64(l); }
            if (raw is ulong ul) { return FieldValue.FromDecimal(Convert.ToDecimal(ul, CultureInfo.InvariantCulture)); }
            return null;
        }

        private static FieldValue? FromScalar(object raw)
        {
            if (raw is string s) { return FieldValue.FromString(s); }
            if (raw is bool b) { return FieldValue.FromBoolean(b); }
            if (raw is decimal dec) { return FieldValue.FromDecimal(dec); }
            if (raw is float fl) { return FieldValue.FromDouble(fl); }
            if (raw is double db) { return FieldValue.FromDouble(db); }
            return null;
        }

        private static FieldValue? FromTemporal(object raw)
        {
            if (raw is DateTime dt)
            {
                DateTime utc = dt.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(dt, DateTimeKind.Utc) : dt.ToUniversalTime();
                return FieldValue.FromDateTimeOffset(new DateTimeOffset(utc));
            }
            if (raw is DateTimeOffset dto) { return FieldValue.FromDateTimeOffset(dto); }
            return null;
        }

        private static object ToDbScalarValue(FieldValue value)
        {
            return value.Kind switch
            {
                FieldValueKind.String => (string)value.Value!,
                FieldValueKind.Boolean => (bool)value.Value!,
                FieldValueKind.Int64 => (long)value.Value!,
                FieldValueKind.Decimal => (decimal)value.Value!,
                FieldValueKind.Double => (double)value.Value!,
                _ => throw new InvalidOperationException("Unsupported value kind: " + value.Kind + ".")
            };
        }
    }

    /// <summary>Writes rows into an existing MySQL table using parameterized upserts through IMySqlHelper's transaction helper.</summary>
    public sealed class MySqlRecordTarget : IRecordTarget
    {
        private readonly IReadOnlyList<string> _columns;
        private readonly IReadOnlyDictionary<string, string> _columnsSql;
        private readonly IMySqlHelper _helper;
        private readonly string _keyColumn;
        private readonly string _tableSql;

        /// <summary>Creates target.</summary>
        public MySqlRecordTarget(IMySqlHelper helper, string? schema, string table, IReadOnlyList<string> columns, string keyColumn)
        {
            _helper = helper ?? throw new ArgumentNullException(nameof(helper));
            _tableSql = MySqlIdentifier.QuoteQualified(schema, table);
            _keyColumn = keyColumn ?? throw new ArgumentNullException(nameof(keyColumn));
            if (string.IsNullOrWhiteSpace(keyColumn)) { throw new ArgumentException("keyColumn is required.", nameof(keyColumn)); }
            _columns = columns ?? throw new ArgumentNullException(nameof(columns));
            if (_columns.Count == 0) { throw new ArgumentException("columns must not be empty.", nameof(columns)); }
            Dictionary<string, string> quoted = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string col in _columns)
            {
                if (quoted.ContainsKey(col)) { throw new ArgumentException("Duplicate column '" + col + "'.", nameof(columns)); }
                quoted[col] = MySqlIdentifier.Quote(col, nameof(columns));
            }
            if (!quoted.ContainsKey(keyColumn)) { throw new ArgumentException("Columns must include key column.", nameof(keyColumn)); }
            _columnsSql = quoted;
        }

        /// <summary>Capabilities.</summary>
        public AdapterCapabilities Capabilities { get; } = new AdapterCapabilities(false, true, true, true, true, true);

        /// <summary>Aborts.</summary>
        public Task AbortAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        /// <summary>Commits/finalizes.</summary>
        public Task CompleteAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        /// <summary>Disposes.</summary>
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        /// <summary>No-op (target schema must pre-exist).</summary>
        public Task PrepareAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        /// <summary>Writes batch in a transaction.</summary>
        public async Task<IReadOnlyList<RecordOutcome>> WriteBatchAsync(IReadOnlyList<MigrationRecord> batch, bool dryRun, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(batch);
            List<RecordOutcome> outcomes = new List<RecordOutcome>(batch.Count);
            if (dryRun)
            {
                foreach (MigrationRecord record in batch)
                {
                    outcomes.Add(ValidateRecord(record));
                }
                return outcomes;
            }

            try
            {
                await _helper.ExecuteInTransactionAsync(async () =>
                {
                    foreach (MigrationRecord record in batch)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        RecordOutcome? invalid = InvalidOutcome(record);
                        if (invalid != null)
                        {
                            outcomes.Add(invalid);
                            continue;
                        }
                        UpsertSql? upsert = BuildUpsertSql(record);
                        if (upsert == null)
                        {
                            outcomes.Add(new RecordOutcome(record.SourceKey, RecordOutcomeKind.Quarantined, null, "No writable columns."));
                            continue;
                        }
                        await _helper.ExecuteRawSqlAsync(upsert.Sql, upsert.Parameters).ConfigureAwait(false);
                        outcomes.Add(new RecordOutcome(record.SourceKey, RecordOutcomeKind.Written, record.SourceKey, null));
                    }
                }).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogMessage.Error("MySqlRecordTarget.WriteBatchAsync failed; transaction rolled back. targetTable=" + _tableSql + " batchKeys=" + RecordSupport.BatchRange(batch), ex);
                MarkBatchUnknown(outcomes, batch, "MySQL batch failed; outcome unknown.");
                return outcomes;
            }
            return outcomes;
        }

        private UpsertSql? BuildUpsertSql(MigrationRecord record)
        {
            List<string> cols = new List<string>();
            List<string> parms = new List<string>();
            List<string> updates = new List<string>();
            List<object> parameters = new List<object>();
            foreach (string col in _columns)
            {
                if (!record.Fields.TryGetValue(col, out FieldValue? value) || value.Kind == FieldValueKind.Absent)
                {
                    continue;
                }
                string param = "{" + parameters.Count.ToString(CultureInfo.InvariantCulture) + "}";
                cols.Add(_columnsSql[col]);
                parms.Add(param);
                parameters.Add(MySqlValueCodec.ToDbParameterValue(value));
                if (!string.Equals(col, _keyColumn, StringComparison.Ordinal))
                {
                    updates.Add(_columnsSql[col] + " = VALUES(" + _columnsSql[col] + ")");
                }
            }
            if (cols.Count == 0)
            {
                return null;
            }
            string columnList = string.Join(", ", cols);
            string valueList = string.Join(", ", parms);
            string keyColumnSql = _columnsSql[_keyColumn];
            string updateClause = updates.Count > 0
                ? string.Join(", ", updates)
                : string.Concat(keyColumnSql, " = VALUES(", keyColumnSql, ")");
            string sql = string.Concat("INSERT INTO ", _tableSql, " (", columnList, ") VALUES (", valueList, ") ON DUPLICATE KEY UPDATE ", updateClause);
            return new UpsertSql(sql, parameters.ToArray());
        }

        private RecordOutcome? InvalidOutcome(MigrationRecord record)
        {
            RecordOutcome? missing = RecordSupport.MissingKey(record, _keyColumn);
            if (missing != null) { return missing; }
            foreach (KeyValuePair<string, FieldValue> pair in record.Fields)
            {
                if (!_columnsSql.ContainsKey(pair.Key))
                {
                    return new RecordOutcome(record.SourceKey, RecordOutcomeKind.Quarantined, null, "Unknown target column.");
                }
                if (pair.Value.Kind == FieldValueKind.ObjectId)
                {
                    return new RecordOutcome(record.SourceKey, RecordOutcomeKind.Quarantined, null, "Unsupported MySQL target type for field '" + pair.Key + "': ObjectId.");
                }
            }
            return null;
        }

        private static void MarkBatchUnknown(List<RecordOutcome> outcomes, IReadOnlyList<MigrationRecord> batch, string message)
        {
            int existing = outcomes.Count;
            for (int i = 0; i < existing; i++)
            {
                if (outcomes[i].Kind != RecordOutcomeKind.Quarantined)
                {
                    outcomes[i] = RecordSupport.UnknownOutcome(batch[i], message);
                }
            }
            for (int i = existing; i < batch.Count; i++)
            {
                outcomes.Add(RecordSupport.UnknownOutcome(batch[i], message));
            }
        }

        private RecordOutcome ValidateRecord(MigrationRecord record)
        {
            RecordOutcome? invalid = InvalidOutcome(record);
            if (invalid != null) { return invalid; }
            return RecordSupport.WouldWrite(record);
        }

        private sealed class UpsertSql
        {
            internal UpsertSql(string sql, object[] parameters)
            {
                Sql = sql;
                Parameters = parameters;
            }

            internal object[] Parameters { get; }
            internal string Sql { get; }
        }
    }
}
