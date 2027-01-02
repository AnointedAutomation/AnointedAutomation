// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Logging;
using AnointedAutomation.Logging.Buffers;
using Npgsql;
using NpgsqlTypes;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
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

        /// <summary>The number of rows, optionally filtered by raw SQL with typed parameters.</summary>
        Task<long> CountAsync(string? whereSql = null, IEnumerable<PgParameter>? parameters = null, CancellationToken cancellationToken = default);

        /// <summary>Deletes the row with <paramref name="id"/>; when <paramref name="useConcurrency"/> is true and the entity has a <c>Version</c> property, the delete also matches the current version.</summary>
        Task<int> DeleteAsync(object id, object? version = null, bool useConcurrency = false, CancellationToken cancellationToken = default);

        /// <summary>True if a row with <paramref name="id"/> exists.</summary>
        Task<bool> ExistsAsync(object id, CancellationToken cancellationToken = default);

        /// <summary>Every row, optionally ordered by a column.</summary>
        Task<List<T>> GetAllAsync(string? orderBy = null, bool? descending = null, CancellationToken cancellationToken = default);

        /// <summary>The first row matching <paramref name="id"/>, or default.</summary>
        Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default);

        /// <summary>A page of rows ordered by the key (keyset pagination). Pass <paramref name="after"/> to continue from the last key of the previous page.</summary>
        Task<List<T>> GetPagedAsync(int limit, object? after = null, bool? descending = null, CancellationToken cancellationToken = default);

        /// <summary>Inserts <paramref name="entity"/> only when no row with the same key exists (unique target enforced by a unique index).</summary>
        Task<bool> TryInsertAsync(T entity, CancellationToken cancellationToken = default);

        /// <summary>Updates <paramref name="entity"/> by key; when <paramref name="useConcurrency"/> is true and the entity has a <c>Version</c> property, the update also matches the current version.</summary>
        Task<int> UpdateAsync(T entity, bool useConcurrency = false, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Generic repository implementation over native PostgreSQL.
    /// </summary>
    /// <typeparam name="T">The entity type this repository manages.</typeparam>
    public class GenericRepository<T> : BufferedLogSource, IGenericRepository<T> where T : class
    {
        private const string TableKey = "table";

        private static readonly ConcurrentQueue<LogMessage> repoLogs = new ConcurrentQueue<LogMessage>();
        private static readonly IReadOnlyDictionary<Type, NpgsqlDbType> TypeMap = new Dictionary<Type, NpgsqlDbType>
        {
            [typeof(string)] = NpgsqlDbType.Text,
            [typeof(int)] = NpgsqlDbType.Integer,
            [typeof(uint)] = NpgsqlDbType.Integer,
            [typeof(long)] = NpgsqlDbType.Bigint,
            [typeof(ulong)] = NpgsqlDbType.Bigint,
            [typeof(bool)] = NpgsqlDbType.Boolean,
            [typeof(DateTime)] = NpgsqlDbType.Timestamp,
            [typeof(DateTimeOffset)] = NpgsqlDbType.TimestampTz,
            [typeof(Guid)] = NpgsqlDbType.Uuid,
            [typeof(decimal)] = NpgsqlDbType.Numeric,
            [typeof(double)] = NpgsqlDbType.Double,
            [typeof(float)] = NpgsqlDbType.Real,
            [typeof(byte[])] = NpgsqlDbType.Bytea
        };

        private readonly bool _hasVersion;
        private readonly IReadOnlyList<PropertyInfo> _columns;
        private readonly IPostgreSqlHelper _helper;
        private readonly PropertyInfo _keyProperty;
        private readonly string _quotedKeyColumn;
        private readonly string _rawTableName;
        private readonly string? _schema;
        private readonly string _tableName;

        /// <summary>
        /// Creates a repository for <typeparamref name="T"/>.
        /// </summary>
        /// <param name="helper">The shared helper (its data source pool is used for every connection).</param>
        /// <param name="tableName">The table name (unquoted; will be quoted for case-sensitive/reserved safety).</param>
        /// <param name="schema">Optional schema, overriding the helper's default.</param>
        /// <param name="keyPropertyName">The primary key property name; defaults to <c>Id</c>.</param>
        /// <exception cref="ArgumentNullException"><paramref name="helper"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="tableName"/> is empty, or the key property is missing/not writable.</exception>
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
            _schema = schema;
            if (_schema == null)
            {
                _schema = helper.Schema;
            }

            _rawTableName = tableName;
            _tableName = QuoteTable();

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
            _hasVersion = typeof(T).GetProperty("Version", BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase) != null;
        }

        /// <summary>The fully-quoted table name this repository targets.</summary>
        public string TableName => _tableName;

        /// <summary>Inserts <paramref name="entity"/>, reads back database-generated key values, and returns it.</summary>
        public async Task<T> AddAsync(T entity, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(entity);
            (string columnSql, PgParameter[] parameters) = InsertSql(entity);
            string sql = $"INSERT INTO {_tableName} ({columnSql}) VALUES ({ParameterPlaceholders(parameters.Length)}) RETURNING {_quotedKeyColumn}";
            object? key = await _helper.ExecuteScalarAsync<object>(sql, parameters, cancellationToken).ConfigureAwait(false);
            SetKey(entity, key);
            AddLog(LogMessage.Info("Inserted entity", (TableKey, _rawTableName), ("key", _keyProperty.Name)));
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

        /// <summary>The number of rows, optionally filtered by raw SQL with typed parameters.</summary>
        public async Task<long> CountAsync(string? whereSql = null, IEnumerable<PgParameter>? parameters = null, CancellationToken cancellationToken = default)
        {
            string sql = $"SELECT count(*) FROM {_tableName}{WhereSql(whereSql)}";
            IEnumerable<PgParameter> usedParameters;
            if (parameters == null)
            {
                usedParameters = Array.Empty<PgParameter>();
            }
            else
            {
                usedParameters = parameters;
            }

            object? result = await _helper.ExecuteScalarAsync<object>(sql, usedParameters, cancellationToken).ConfigureAwait(false);
            return result == null || result == DBNull.Value ? 0 : Convert.ToInt64(result, CultureInfo.InvariantCulture);
        }

        /// <summary>Deletes the row with <paramref name="id"/>; when <paramref name="useConcurrency"/> is true and the entity has a <c>Version</c> property, the delete also matches the current version.</summary>
        public async Task<int> DeleteAsync(object id, object? version = null, bool useConcurrency = false, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(id);
            List<PgParameter> parameters = new List<PgParameter>
            {
                KeyParameter(id)
            };
            string sql;
            if (useConcurrency && _hasVersion && version != null)
            {
                sql = $"DELETE FROM {_tableName} WHERE {_quotedKeyColumn} = @p0 AND version = @p1";
                parameters.Add(ValueParameter(GetVersionProperty(), "p1", version));
            }
            else
            {
                sql = $"DELETE FROM {_tableName} WHERE {_quotedKeyColumn} = @p0";
            }

            int affected = await _helper.ExecuteNonQueryAsync(sql, parameters, cancellationToken).ConfigureAwait(false);
            AddLog(LogMessage.Info("Deleted entities", (TableKey, _rawTableName), ("affected", affected)));
            return affected;
        }

        /// <summary>True if a row with <paramref name="id"/> exists.</summary>
        public async Task<bool> ExistsAsync(object id, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(id);
            string sql = $"SELECT 1 FROM {_tableName} WHERE {_quotedKeyColumn} = @p0 LIMIT 1";
            object? result = await _helper.ExecuteScalarAsync<object>(sql, new[] { KeyParameter(id) }, cancellationToken).ConfigureAwait(false);
            return result != null && result != DBNull.Value;
        }

        /// <summary>Every row, optionally ordered by a column.</summary>
        public async Task<List<T>> GetAllAsync(string? orderBy = null, bool? descending = null, CancellationToken cancellationToken = default)
        {
            string sql = $"SELECT {SelectColumnSql()} FROM {_tableName}{OrderBySql(orderBy, descending)}";
            return await CollectAsync(sql, Array.Empty<PgParameter>(), cancellationToken).ConfigureAwait(false);
        }

        /// <summary>The first row matching <paramref name="id"/>, or default.</summary>
        public async Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(id);
            string sql = $"SELECT {SelectColumnSql()} FROM {_tableName} WHERE {_quotedKeyColumn} = @p0 LIMIT 1";
            return await _helper.QueryFirstOrDefaultAsync(sql, Map, new[] { KeyParameter(id) }, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>A page of rows ordered by the key (keyset pagination). Pass <paramref name="after"/> to continue from the last key of the previous page.</summary>
        public async Task<List<T>> GetPagedAsync(int limit, object? after = null, bool? descending = null, CancellationToken cancellationToken = default)
        {
            if (limit <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(limit), "The page limit must be greater than zero.");
            }

            bool desc = descending.HasValue && descending.Value;
            string op = desc ? "<" : ">";
            string where = after == null ? string.Empty : $"WHERE {_quotedKeyColumn} {op} @p0";
            PgParameter[] parameters = after == null ? Array.Empty<PgParameter>() : new[] { new PgParameter("p0", DbType(after.GetType()), after) };
            string sql = $"SELECT {SelectColumnSql()} FROM {_tableName}{where} ORDER BY {_quotedKeyColumn} {(desc ? "DESC" : "ASC")} LIMIT @p{parameters.Length}";
            List<PgParameter> allParams = new List<PgParameter>(parameters) { new PgParameter("p" + parameters.Length, DbType(typeof(int)), limit) };
            return await CollectAsync(sql, allParams, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Inserts <paramref name="entity"/> only when no row with the same key exists (unique target enforced by a unique index).</summary>
        public async Task<bool> TryInsertAsync(T entity, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(entity);
            (string columnSql, PgParameter[] parameters) = InsertSql(entity);
            string sql = $"INSERT INTO {_tableName} ({columnSql}) VALUES ({ParameterPlaceholders(parameters.Length)}) ON CONFLICT ({_quotedKeyColumn}) DO NOTHING RETURNING {_quotedKeyColumn}";
            object? key = await _helper.ExecuteScalarAsync<object>(sql, parameters, cancellationToken).ConfigureAwait(false);
            bool inserted = key != null && key != DBNull.Value;
            if (inserted)
            {
                SetKey(entity, key);
                AddLog(LogMessage.Info("Inserted entity (try insert)", (TableKey, _rawTableName)));
            }
            else
            {
                AddLog(LogMessage.Info("Try insert skipped duplicate key", (TableKey, _rawTableName), ("key", _keyProperty.Name)));
            }

            return inserted;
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

                assignments.Add($"{QuoteColumn(column.Name)} = @p{index}");
                parameters.Add(ValueParameter(column, "p" + index, column.GetValue(entity)));
                index++;
            }

            string where = $"{_quotedKeyColumn} = @p{index}";
            parameters.Add(KeyParameter(id, "p" + index));
            index++;

            if (useConcurrency && _hasVersion)
            {
                PropertyInfo versionProperty = GetVersionProperty();
                where += $" AND version = @p{index}";
                parameters.Add(ValueParameter(versionProperty, "p" + index, versionProperty.GetValue(entity)));
            }

            string sql = $"UPDATE {_tableName} SET {string.Join(", ", assignments)} WHERE {where}";
            int affected = await _helper.ExecuteNonQueryAsync(sql, parameters, cancellationToken).ConfigureAwait(false);
            AddLog(LogMessage.Info("Updated entities", (TableKey, _rawTableName), ("affected", affected)));
            return affected;
        }

        private static void AddLog(LogMessage logMessage)
        {
            AppendLog(repoLogs, logMessage);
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

        private static object ConvertValue(object value, Type targetType)
        {
            Type? nullableUnderlying = Nullable.GetUnderlyingType(targetType);
            Type underlying;
            if (nullableUnderlying == null)
            {
                underlying = targetType;
            }
            else
            {
                underlying = nullableUnderlying;
            }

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
            Type? nullableUnderlying = Nullable.GetUnderlyingType(type);
            Type underlying;
            if (nullableUnderlying == null)
            {
                underlying = type;
            }
            else
            {
                underlying = nullableUnderlying;
            }

            NpgsqlDbType dbType;
            if (TypeMap.TryGetValue(underlying, out dbType))
            {
                return dbType;
            }

            return NpgsqlDbType.Text;
        }

        private static PropertyInfo GetVersionProperty()
        {
            PropertyInfo? version = typeof(T).GetProperty("Version", BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (version == null)
            {
                throw new InvalidOperationException($"Type {typeof(T).Name} declares no Version property.");
            }

            return version;
        }

        private (string columnSql, PgParameter[] parameters) InsertSql(T entity)
        {
            List<string> columns = new List<string>();
            List<PgParameter> parameters = new List<PgParameter>();
            int index = 0;
            foreach (PropertyInfo column in _columns)
            {
                columns.Add(QuoteColumn(column.Name));
                parameters.Add(ValueParameter(column, "p" + index++, column.GetValue(entity)));
            }

            return (string.Join(", ", columns), parameters.ToArray());
        }

        private PgParameter KeyParameter(object id, string name = "p0") => ValueParameter(_keyProperty, name, id);

        private T Map(NpgsqlDataReader reader)
        {
            T entity = Activator.CreateInstance<T>();
            int[] ordinals = new int[_columns.Count];
            for (int i = 0; i < _columns.Count; i++)
            {
                string column = _columns[i].Name;
                try
                {
                    ordinals[i] = reader.GetOrdinal(column);
                }
                catch (IndexOutOfRangeException ex)
                {
                    AddLog(LogMessage.Warning($"Column '{column}' was not found in the result set for table '{_rawTableName}'.", ex));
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

        private string OrderBySql(string? orderBy, bool? descending)
        {
            if (string.IsNullOrWhiteSpace(orderBy))
            {
                return string.Empty;
            }

            bool desc = descending.HasValue && descending.Value;
            string direction = desc ? "DESC" : "ASC";
            return $" ORDER BY {QuoteColumn(orderBy)} {direction}";
        }

        private static string ParameterPlaceholders(int count)
        {
            string[] parts = new string[count];
            for (int i = 0; i < count; i++)
            {
                parts[i] = "@p" + i;
            }

            return string.Join(", ", parts);
        }

        private string QuoteColumn(string columnName) => QuoteIdentifier(columnName);

        private string QuoteIdentifier(string segment) => _helper.QuoteIdentifier(segment);

        private string QuoteTable()
        {
            string segment = string.IsNullOrWhiteSpace(_schema) ? _rawTableName : $"{_schema}.{_rawTableName}";
            string[] parts = segment.Split('.');
            return string.Join(".", parts.Select(QuoteIdentifier));
        }

        private string SelectColumnSql() => string.Join(", ", typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead)
            .Select(p => $"{QuoteColumn(p.Name)} AS {QuoteColumn(p.Name)}"));

        private void SetKey(T entity, object? key)
        {
            if (key == null || key == DBNull.Value)
            {
                return;
            }

            object converted = ConvertValue(key, _keyProperty.PropertyType);
            _keyProperty.SetValue(entity, converted);
        }

        private static int? Size(Type type)
        {
            Type? nullableUnderlying = Nullable.GetUnderlyingType(type);
            Type underlying;
            if (nullableUnderlying == null)
            {
                underlying = type;
            }
            else
            {
                underlying = nullableUnderlying;
            }

            return underlying == typeof(string) ? -1 : null;
        }

        private static PgParameter ValueParameter(PropertyInfo property, string name, object? value)
        {
            return new PgParameter(name, DbType(property.PropertyType), value, Size(property.PropertyType));
        }

        private static string WhereSql(string? whereSql)
        {
            return string.IsNullOrWhiteSpace(whereSql) ? string.Empty : $" WHERE {whereSql}";
        }
    }
}
