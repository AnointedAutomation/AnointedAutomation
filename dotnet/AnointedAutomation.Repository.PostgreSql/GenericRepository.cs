// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Logging;
using AnointedAutomation.Logging.Buffers;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.PostgreSql
{
    /// <summary>
    /// Generic CRUD over native PostgreSQL. Entities map by convention: public readable/writable properties become
    /// <c>snake_case</c> columns, the property named <c>Id</c> (configurable) is the primary key, and all statements are
    /// parameterized. No LINQ provider is involved; filters and ordering are supplied as raw SQL with typed parameters.
    /// </summary>
    /// <typeparam name="T">The entity type this repository manages.</typeparam>
    public interface IGenericRepository<T> where T : class
    {
        /// <summary>The fully-quoted table name this repository targets.</summary>
        string TableName { get; }

        /// <summary>Inserts <paramref name="entity"/>, reads back database-generated key values, and returns it.</summary>
        Task<T> AddAsync(T entity, CancellationToken cancellationToken = default);

        /// <summary>Inserts every entity, returning the number of rows inserted.</summary>
        Task<int> AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default);

        /// <summary>Inserts <paramref name="entity"/> only when no row with the same key exists (unique target enforced by a unique index).</summary>
        Task<bool> TryInsertAsync(T entity, CancellationToken cancellationToken = default);

        /// <summary>True if a row with <paramref name="id"/> exists.</summary>
        Task<bool> ExistsAsync(object id, CancellationToken cancellationToken = default);

        /// <summary>The number of rows, optionally filtered by raw SQL with typed parameters.</summary>
        Task<long> CountAsync(string? whereSql = null, IEnumerable<PgParameter>? parameters = null, CancellationToken cancellationToken = default);

        /// <summary>The first row matching <paramref name="id"/>, or default.</summary>
        Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default);

        /// <summary>Every row, optionally ordered by a column.</summary>
        Task<List<T>> GetAllAsync(string? orderBy = null, bool? descending = null, CancellationToken cancellationToken = default);

        /// <summary>A page of rows ordered by the key (keyset pagination). Pass <paramref name="after"/> to continue from the last key of the previous page.</summary>
        Task<List<T>> GetPagedAsync(int limit, object? after = null, bool? descending = null, CancellationToken cancellationToken = default);

        /// <summary>Updates <paramref name="entity"/> by key; when <paramref name="useConcurrency"/> is true and the entity has a <c>Version</c> property, the update also matches the current version.</summary>
        Task<int> UpdateAsync(T entity, bool useConcurrency = false, CancellationToken cancellationToken = default);

        /// <summary>Deletes the row with <paramref name="id"/>; when <paramref name="useConcurrency"/> is true and the entity has a <c>Version</c> property, the delete also matches the current version.</summary>
        Task<int> DeleteAsync(object id, object? version = null, bool useConcurrency = false, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Generic repository implementation over native PostgreSQL.
    /// </summary>
    /// <typeparam name="T">The entity type this repository manages.</typeparam>
    public class GenericRepository<T> : BufferedLogSource, IGenericRepository<T> where T : class
    {
        private static readonly ConcurrentQueue<LogMessage> repoLogs = new ConcurrentQueue<LogMessage>();

        private readonly IPostgreSqlHelper _helper;
        private readonly string _tableName;
        private readonly string _schema;
        private readonly string _quotedTable;
        private readonly PropertyInfo _keyProperty;
        private readonly string _quotedKeyColumn;
        private readonly IReadOnlyList<PropertyInfo> _columns;
        private readonly bool _hasVersion;

        /// <summary>
        /// Creates a repository for <typeparamref name="T"/>.
        /// </summary>
        /// <param name="helper">The shared helper (its data source pool is used for every connection).</param>
        /// <param name="tableName">The table name (unquoted; will be quoted for case-sensitive/reserved safety).</param>
        /// <param name="schema">Optional schema, overriding the helper's default.</param>
        /// <param name="keyPropertyName">The primary key property name; defaults to <c>Id</c>.</param>
        /// <exception cref="ArgumentNullException"><paramref="helper"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref="tableName"/> is empty, or the key property is missing/not writable.</exception>
        public GenericRepository(IPostgreSqlHelper helper, string tableName, string? schema = null, string keyPropertyName = "Id")
        {
            ArgumentNullException.ThrowIfNull(helper);
            ArgumentNullException.ThrowIfNull(tableName);
            if (tableName.Length == 0)
            {
                throw new ArgumentException("The table name must not be empty.", nameof(tableName));
            }

            ArgumentNullException.ThrowIfNull(keyPropertyName);
            if (keyPropertyName.Length == 0)
            {
                throw new ArgumentException("The key property name must not be empty.", nameof(keyPropertyName));
            }

            _helper = helper;
            _schema = schema ?? helper.Schema;
            _tableName = tableName;
            _quotedTable = QuoteTable();

            PropertyInfo? keyProperty = typeof(T).GetProperty(keyPropertyName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (keyProperty == null || !keyProperty.CanRead || !keyProperty.CanWrite)
            {
                throw new ArgumentException($"Type {typeof(T).Name} has no public readable/writable key property named '{keyPropertyName}'.", nameof(keyPropertyName));
            }

            _keyProperty = keyProperty;
            _quotedKeyColumn = QuoteColumn(keyProperty.Name);

            List<PropertyInfo> columns = new List<PropertyInfo>();
            foreach (PropertyInfo property in typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.CanRead && property.CanWrite)
                {
                    columns.Add(property);
                }
            }

            _columns = columns;
            _hasVersion = typeof(T).GetProperty("Version", BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase) is not null;
        }

        /// <summary>The fully-quoted table name this repository targets.</summary>
        public string TableName => _quotedTable;

        /// <summary>Inserts <paramref name="entity"/>, reads back database-generated key values, and returns it.</summary>
        public async Task<T> AddAsync(T entity, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(entity);
            (string columnSql, PgParameter[] parameters) = InsertSql(entity);
            string sql = $"INSERT INTO {_quotedTable} ({columnSql}) VALUES ({ParameterPlaceholders(parameters.Length)}) RETURNING {_quotedKeyColumn}";
            object? key = await _helper.ExecuteScalarAsync(sql, parameters, cancellationToken).ConfigureAwait(false);
            SetKey(entity, key);
            AddLog(LogMessage.Info("Inserted entity", ("table", _tableName), ("key", _keyProperty.Name)));
            return entity;
        }

        /// <summary>Inserts every entity, returning the number of rows inserted.</summary>
        public async Task<int> AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(entities);
            int total = 0;
            foreach (T entity in entities)
            {
                await AddAsync(entity, cancellationToken).ConfigureAwait(false);
                total++;
            }

            return total;
        }

        /// <summary>Inserts <paramref name="entity"/> only when no row with the same key exists (unique target enforced by a unique index).</summary>
        public async Task<bool> TryInsertAsync(T entity, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(entity);
            (string columnSql, PgParameter[] parameters) = InsertSql(entity);
            string sql = $"INSERT INTO {_quotedTable} ({columnSql}) VALUES ({ParameterPlaceholders(parameters.Length)}) ON CONFLICT ({_quotedKeyColumn}) DO NOTHING RETURNING {_quotedKeyColumn}";
            object? key = await _helper.ExecuteScalarAsync(sql, parameters, cancellationToken).ConfigureAwait(false);
            bool inserted = key is not null && key != DBNull.Value;
            if (inserted)
            {
                SetKey(entity, key);
                AddLog(LogMessage.Info("Inserted entity (try insert)", ("table", _tableName)));
            }
            else
            {
                AddLog(LogMessage.Info("Try insert skipped duplicate key", ("table", _tableName), ("key", _keyProperty.Name)));
            }

            return inserted;
        }

        /// <summary>True if a row with <paramref name="id"/> exists.</summary>
        public async Task<bool> ExistsAsync(object id, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(id);
            string sql = $"SELECT 1 FROM {_quotedTable} WHERE {_quotedKeyColumn} = @p0 LIMIT 1";
            object? result = await _helper.ExecuteScalarAsync(sql, new[] { KeyParameter(id) }, cancellationToken).ConfigureAwait(false);
            return result is not null && result != DBNull.Value;
        }

        /// <summary>The number of rows, optionally filtered by raw SQL with typed parameters.</summary>
        public async Task<long> CountAsync(string? whereSql = null, IEnumerable<PgParameter>? parameters = null, CancellationToken cancellationToken = default)
        {
            string sql = $"SELECT count(*) FROM {_quotedTable}" + (string.IsNullOrWhiteSpace(whereSql) ? string.Empty : " WHERE " + whereSql);
            object? result = await _helper.ExecuteScalarAsync(sql, parameters ?? Array.Empty<PgParameter>(), cancellationToken).ConfigureAwait(false);
            return result == null || result == DBNull.Value ? 0 : Convert.ToInt64(result, CultureInfo.InvariantCulture);
        }

        /// <summary>The first row matching <paramref name="id"/>, or default.</summary>
        public async Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(id);
            string sql = $"SELECT {SelectColumnSql()} FROM {_quotedTable} WHERE {_quotedKeyColumn} = @p0 LIMIT 1";
            return await _helper.QueryFirstOrDefaultAsync(sql, Map, new[] { KeyParameter(id) }, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Every row, optionally ordered by a column.</summary>
        public async Task<List<T>> GetAllAsync(string? orderBy = null, bool? descending = null, CancellationToken cancellationToken = default)
        {
            string sql = $"SELECT {SelectColumnSql()} FROM {_quotedTable}" + OrderBySql(orderBy, descending);
            return await CollectAsync(sql, Array.Empty<PgParameter>(), cancellationToken).ConfigureAwait(false);
        }

        /// <summary>A page of rows ordered by the key (keyset pagination). Pass <paramref name="after"/> to continue from the last key of the previous page.</summary>
        public async Task<List<T>> GetPagedAsync(int limit, object? after = null, bool? descending = null, CancellationToken cancellationToken = default)
        {
            if (limit <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(limit), "The page limit must be greater than zero.");
            }

            bool desc = descending ?? false;
            string op = desc ? "<" : ">";
            string where = after == null ? string.Empty : $"WHERE {_quotedKeyColumn} {op} @p0";
            PgParameter[] parameters = after == null ? Array.Empty<PgParameter>() : new[] { new PgParameter("p0", DbType(after.GetType()), after) };
            string sql = $"SELECT {SelectColumnSql()} FROM {_quotedTable}{where} ORDER BY {_quotedKeyColumn} {(desc ? "DESC" : "ASC")} LIMIT @p{parameters.Length}";
            var allParams = new List<PgParameter>(parameters) { new PgParameter("p" + parameters.Length, DbType(typeof(int)), limit) };
            return await CollectAsync(sql, allParams, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Updates <paramref name="entity"/> by key; when <paramref name="useConcurrency"/> is true and the entity has a <c>Version</c> property, the update also matches the current version.</summary>
        public async Task<int> UpdateAsync(T entity, bool useConcurrency = false, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(entity);
            object id = _keyProperty.GetValue(entity)!;
            List<string> assignments = new List<string>();
            List<PgParameter> parameters = new List<PgParameter>();
            int index = 0;
            foreach (PropertyInfo column in _columns)
            {
                if (column == _keyProperty)
                {
                    continue;
                }

                assignments.Add($"{QuoteColumn(column.Name)} = @p{index++}");
                parameters.Add(ValueParameter(column, "p" + (index - 1), column.GetValue(entity)));
            }

            assignments.Add($"{_quotedKeyColumn} = @p{index++}");
            parameters.Add(KeyParameter(id));

            if (useConcurrency && _hasVersion)
            {
                PropertyInfo? version = typeof(T).GetProperty("Version", BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                assignments.Add($"version = @p{index++}");
                parameters.Add(ValueParameter(version!, "p" + (index - 1), version!.GetValue(entity)));
                assignments.Add($"WHERE {_quotedKeyColumn} = @p{index++} AND version = @p{index++}");
                parameters.Add(KeyParameter(id));
                parameters.Add(ValueParameter(version!, "p" + (index - 1), version!.GetValue(entity)));
            }
            else
            {
                assignments.Add($"WHERE {_quotedKeyColumn} = @p{index++}");
                parameters.Add(KeyParameter(id));
            }

            string sql = $"UPDATE {_quotedTable} SET {string.Join(", ", assignments.Take(assignments.Count - (useConcurrency && _hasVersion ? 3 : 1)))} " +
                         $"{(useConcurrency && _hasVersion ? $"WHERE {_quotedKeyColumn} = @p{index - 3} AND version = @p{index - 2}" : $"WHERE {_quotedKeyColumn} = @p{index - 1}")}";
            int affected = await _helper.ExecuteNonQueryAsync(sql, parameters, cancellationToken).ConfigureAwait(false);
            AddLog(LogMessage.Info("Updated entities", ("table", _tableName), ("affected", affected)));
            return affected;
        }

        /// <summary>Deletes the row with <paramref name="id"/>; when <paramref name="useConcurrency"/> is true and the entity has a <c>Version</c> property, the delete also matches the current version.</summary>
        public async Task<int> DeleteAsync(object id, object? version = null, bool useConcurrency = false, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(id);
            List<PgParameter> parameters = new List<PgParameter>
            {
                KeyParameter(id)
            };
            string sql = useConcurrency && _hasVersion && version is not null
                ? $"DELETE FROM {_quotedTable} WHERE {_quotedKeyColumn} = @p0 AND version = @p1"
                : $"DELETE FROM {_quotedTable} WHERE {_quotedKeyColumn} = @p0";

            if (useConcurrency && _hasVersion && version is not null)
            {
                parameters.Add(ValueParameter(typeof(T).GetProperty("Version", BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase)!, "p1", version));
            }

            int affected = await _helper.ExecuteNonQueryAsync(sql, parameters, cancellationToken).ConfigureAwait(false);
            AddLog(LogMessage.Info("Deleted entities", ("table", _tableName), ("affected", affected)));
            return affected;
        }

        private string QuoteTable()
        {
            string segment = string.IsNullOrWhiteSpace(_schema) ? _tableName : _schema + "." + _tableName;
            string[] parts = segment.Split('.');
            return string.Join(".", parts.Select(QuoteIdentifier));
        }

        private string QuoteColumn(string columnName) => QuoteIdentifier(columnName);

        private string QuoteIdentifier(string segment) => _helper.QuoteIdentifier(segment);

        private static string SelectColumnSql() => string.Join(", ", typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead)
            .Select(p => QuoteColumn(p.Name) + " AS " + QuoteColumn(p.Name)));

        private string OrderBySql(string? orderBy, bool? descending)
        {
            if (string.IsNullOrWhiteSpace(orderBy))
            {
                return string.Empty;
            }

            return " ORDER BY " + QuoteColumn(orderBy) + (descending ?? false ? " DESC" : " ASC");
        }

        private static string ParameterPlaceholders(int count)
        {
            var parts = new string[count];
            for (int i = 0; i < count; i++)
            {
                parts[i] = "@p" + i;
            }

            return string.Join(", ", parts);
        }

        private PgParameter KeyParameter(object id) => ValueParameter(_keyProperty, "p0", id);

        private static PgParameter ValueParameter(PropertyInfo property, string name, object? value)
        {
            return new PgParameter(name, DbType(property.PropertyType), value, Size(property.PropertyType));
        }

        private PgParameter ValueParameter(Type type, string name, object? value) => new PgParameter(name, DbType(type), value, Size(type));

        private (string columnSql, PgParameter[] parameters) InsertSql(T entity)
        {
            var columns = new List<string>();
            var parameters = new List<PgParameter>();
            int index = 0;
            foreach (PropertyInfo column in _columns)
            {
                columns.Add(QuoteColumn(column.Name));
                parameters.Add(ValueParameter(column, "p" + index++, column.GetValue(entity)));
            }

            return (string.Join(", ", columns), parameters.ToArray());
        }

        private void SetKey(T entity, object? key)
        {
            if (key == null || key == DBNull.Value)
            {
                return;
            }

            object converted = ConvertValue(key, _keyProperty.PropertyType);
            _keyProperty.SetValue(entity, converted);
        }

        private async Task<List<T>> CollectAsync(string sql, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken)
        {
            List<T> results = new List<T>();
            await foreach (T item in _helper.QueryAsync(sql, Map, parameters, cancellationToken).ConfigureAwait(false))
            {
                results.Add(item);
            }

            return results;
        }

        private T Map(NpgsqlDataReader reader)
        {
            T entity = Activator.CreateInstance<T>()!;
            int[] ordinals = new int[_columns.Count];
            for (int i = 0; i < _columns.Count; i++)
            {
                string column = _columns[i].Name;
                try
                {
                    ordinals[i] = reader.GetOrdinal(column);
                }
                catch (IndexOutOfRangeException)
                {
                    ordinals[i] = -1;
                }
            }

            for (int i = 0; i < _columns.Count; i++)
            {
                int ordinal = ordinals[i];
                if (ordinal < 0 || reader.IsDBNull(ordinal))
                {
                    continue;
                }

                object value = reader.GetValue(ordinal);
                _columns[i].SetValue(entity, ConvertValue(value, _columns[i].PropertyType));
            }

            return entity;
        }

        private static object ConvertValue(object value, Type targetType)
        {
            Type underlying = Nullable.GetUnderlyingType(targetType) ?? targetType;
            if (value == null || value == DBNull.Value)
            {
                return underlying.IsValueType ? Activator.CreateInstance(underlying)! : null!;
            }

            if (underlying.IsInstanceOfType(value))
            {
                return value;
            }

            if (underlying == typeof(Guid) && value is string guidString)
            {
                return Guid.Parse(guidString);
            }

            return Convert.ChangeType(value, underlying, CultureInfo.InvariantCulture);
        }

        private static NpgsqlDbType DbType(Type type)
        {
            Type underlying = Nullable.GetUnderlyingType(type) ?? type;
            if (underlying == typeof(string)) return NpgsqlDbType.Text;
            if (underlying == typeof(int) || underlying == typeof(uint)) return NpgsqlDbType.Integer;
            if (underlying == typeof(long) || underlying == typeof(ulong)) return NpgsqlDbType.Bigint;
            if (underlying == typeof(bool)) return NpgsqlDbType.Boolean;
            if (underlying == typeof(DateTime)) return NpgsqlDbType.Timestamp;
            if (underlying == typeof(DateTimeOffset)) return NpgsqlDbType.Timestamptz;
            if (underlying == typeof(Guid)) return NpgsqlDbType.Uuid;
            if (underlying == typeof(decimal)) return NpgsqlDbType.Numeric;
            if (underlying == typeof(double)) return NpgsqlDbType.Double;
            if (underlying == typeof(float)) return NpgsqlDbType.Real;
            if (underlying == typeof(byte[])) return NpgsqlDbType.Bytea;
            return NpgsqlDbType.Text;
        }

        private static int? Size(Type type)
        {
            Type underlying = Nullable.GetUnderlyingType(type) ?? type;
            return underlying == typeof(string) ? -1 : null;
        }
    }
}
