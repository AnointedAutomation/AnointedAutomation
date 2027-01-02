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
    /// quoted columns with the same name as the property, the property named <c>Id</c> (configurable) is the primary key,
    /// and all statements are parameterized. No LINQ provider is involved; filters and ordering are supplied as raw SQL
    /// with typed parameters.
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
            [typeof(uint)] = NpgsqlDbType.Bigint,
            [typeof(long)] = NpgsqlDbType.Bigint,
            [typeof(ulong)] = NpgsqlDbType.Numeric,
            [typeof(short)] = NpgsqlDbType.Smallint,
            [typeof(ushort)] = NpgsqlDbType.Integer,
            [typeof(byte)] = NpgsqlDbType.Smallint,
            [typeof(sbyte)] = NpgsqlDbType.Smallint,
            [typeof(bool)] = NpgsqlDbType.Boolean,
            [typeof(DateOnly)] = NpgsqlDbType.Date,
            [typeof(DateTime)] = NpgsqlDbType.Timestamp,
            [typeof(DateTimeOffset)] = NpgsqlDbType.TimestampTz,
            [typeof(TimeSpan)] = NpgsqlDbType.Interval,
            [typeof(Guid)] = NpgsqlDbType.Uuid,
            [typeof(decimal)] = NpgsqlDbType.Numeric,
            [typeof(double)] = NpgsqlDbType.Double,
            [typeof(float)] = NpgsqlDbType.Real,
            [typeof(byte[])] = NpgsqlDbType.Bytea
        };

        private readonly bool _hasVersion;
        private readonly IReadOnlyList<string> _columnNames;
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
            _columnNames = columns.Select(property => property.Name).ToList();
            _hasVersion = typeof(T).GetProperty("Version", BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase) != null;
        }

        /// <summary>The fully-quoted table name this repository targets.</summary>
        public string TableName => _tableName;

        /// <summary>Inserts <paramref name="entity"/>, reads back database-generated key values, and returns it.</summary>
        public async Task<T> AddAsync(T entity, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(entity);
            (string columnSql, string valueSql, PgParameter[] parameters) = InsertSql(entity);
            string sql;
            if (columnSql.Length == 0)
            {
                sql = $"INSERT INTO {_tableName} DEFAULT VALUES RETURNING {_quotedKeyColumn}";
            }
            else
            {
                sql = $"INSERT INTO {_tableName} ({columnSql}) VALUES ({valueSql}) RETURNING {_quotedKeyColumn}";
            }

            object? key = await _helper.ExecuteScalarAsync<object>(sql, parameters, cancellationToken).ConfigureAwait(false);
            SetKey(entity, key);
            AddLog(LogMessage.Info("Inserted entity", (TableKey, _rawTableName), ("key", _keyProperty.Name)));
            return entity;
        }

        /// <summary>Inserts every entity, returning the number of rows inserted.</summary>
        public async Task<int> AddRangeAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(entities);
            List<T> items;
            if (entities is List<T> list)
            {
                items = list;
            }
            else
            {
                items = entities.ToList();
            }

            object?[] originalKeys = new object?[items.Count];
            for (int i = 0; i < items.Count; i++)
            {
                originalKeys[i] = _keyProperty.GetValue(items[i]);
            }

            IPostgreSqlTransaction transaction = await _helper.BeginTransactionAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
            await using (transaction)
            {
                try
                {
                    int total = 0;
                    foreach (T entity in items)
                    {
                        await InsertOneAsync(transaction, entity, cancellationToken).ConfigureAwait(false);
                        total++;
                    }

                    await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
                    return total;
                }
                catch (OperationCanceledException)
                {
                    await RestoreKeysAndRollbackAsync(items, originalKeys, transaction).ConfigureAwait(false);
                    throw;
                }
                catch (Exception ex)
                {
                    AddLog(LogMessage.Error($"AddRangeAsync failed for table '{_rawTableName}'.", ex));
                    await RestoreKeysAndRollbackAsync(items, originalKeys, transaction).ConfigureAwait(false);
                    throw;
                }
            }
        }

        /// <summary>Clears repository log messages for <typeparamref name="T"/>.</summary>
        public static void ClearLogs()
        {
            repoLogs.Clear();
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
            if (useConcurrency)
            {
                if (!_hasVersion)
                {
                    throw new InvalidOperationException($"Type {typeof(T).Name} declares no Version property for concurrency checks.");
                }

                if (version == null)
                {
                    throw new ArgumentNullException(nameof(version), "The version must not be null when concurrency is enabled.");
                }

                PropertyInfo versionProperty = GetVersionProperty();
                sql = $"DELETE FROM {_tableName} WHERE {_quotedKeyColumn} = @p0 AND {QuoteColumn(versionProperty.Name)} = @p1";
                parameters.Add(ValueParameter(versionProperty, "p1", version));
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

        /// <summary>The first row matching <paramref name="id"/>, or default.</summary>
        public async Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(id);
            string sql = $"SELECT {SelectColumnSql()} FROM {_tableName} WHERE {_quotedKeyColumn} = @p0 LIMIT 1";
            return await _helper.QueryFirstOrDefaultAsync(sql, _columnNames, MapWithOrdinals, new[] { KeyParameter(id) }, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Gets a snapshot of repository log messages for <typeparamref name="T"/>.</summary>
        public static IList<LogMessage> GetLogs()
        {
            return repoLogs.ToArray();
        }

        /// <summary>A page of rows ordered by the key (keyset pagination). Pass <paramref name="after"/> to continue from the last key of the previous page.</summary>
        public async Task<List<T>> GetPagedAsync(int limit, object? after = null, bool? descending = null, CancellationToken cancellationToken = default)
        {
            if (limit <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(limit), "The page limit must be greater than zero.");
            }

            bool desc = descending == true;
            string op = desc ? "<" : ">";
            string where = after == null ? string.Empty : $" WHERE {_quotedKeyColumn} {op} @p0";
            PgParameter[] parameters = after == null ? Array.Empty<PgParameter>() : new[] { new PgParameter("p0", DbType(after.GetType()), after) };
            string sql = $"SELECT {SelectColumnSql()} FROM {_tableName}{where} ORDER BY {_quotedKeyColumn} {(desc ? "DESC" : "ASC")} LIMIT @p{parameters.Length}";
            List<PgParameter> allParams = new List<PgParameter>(parameters) { new PgParameter("p" + parameters.Length, DbType(typeof(int)), limit) };
            return await CollectAsync(sql, allParams, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Inserts <paramref name="entity"/> only when no row with the same key exists (unique target enforced by a unique index).</summary>
        public async Task<bool> TryInsertAsync(T entity, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(entity);
            (string columnSql, string valueSql, PgParameter[] parameters) = InsertSql(entity);
            string sql;
            if (columnSql.Length == 0)
            {
                sql = $"INSERT INTO {_tableName} DEFAULT VALUES ON CONFLICT ({_quotedKeyColumn}) DO NOTHING RETURNING {_quotedKeyColumn}";
            }
            else
            {
                sql = $"INSERT INTO {_tableName} ({columnSql}) VALUES ({valueSql}) ON CONFLICT ({_quotedKeyColumn}) DO NOTHING RETURNING {_quotedKeyColumn}";
            }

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
            object? keyValue = _keyProperty.GetValue(entity);
            if (keyValue == null)
            {
                throw new ArgumentException("The entity key must not be null.", nameof(entity));
            }

            PropertyInfo? versionProperty = RequireConcurrencyVersion(entity, useConcurrency);
            List<string> assignments = new List<string>();
            List<PgParameter> parameters = new List<PgParameter>();
            int index = 0;
            foreach (PropertyInfo column in _columns)
            {
                if (column == _keyProperty)
                {
                    continue;
                }

                if (versionProperty != null && column == versionProperty)
                {
                    string quotedVersion = QuoteColumn(versionProperty.Name);
                    assignments.Add($"{quotedVersion} = {quotedVersion} + 1");
                    continue;
                }

                assignments.Add($"{QuoteColumn(column.Name)} = @p{index}");
                parameters.Add(ValueParameter(column, "p" + index, column.GetValue(entity)));
                index++;
            }

            string where = $"{_quotedKeyColumn} = @p{index}";
            parameters.Add(KeyParameter(keyValue, "p" + index));
            index++;

            if (versionProperty != null)
            {
                where += $" AND {QuoteColumn(versionProperty.Name)} = @p{index}";
                parameters.Add(ValueParameter(versionProperty, "p" + index, versionProperty.GetValue(entity)));
            }

            string sql = $"UPDATE {_tableName} SET {string.Join(", ", assignments)} WHERE {where}";
            int affected = await _helper.ExecuteNonQueryAsync(sql, parameters, cancellationToken).ConfigureAwait(false);
                        if (affected > 0 && versionProperty != null)
            {
                BumpEntityVersion(versionProperty, entity);
            }

            AddLog(LogMessage.Info("Updated entities", (TableKey, _rawTableName), ("affected", affected)));
            return affected;
        }

        private static void AddLog(LogMessage logMessage)
        {
            AppendLog(repoLogs, logMessage);
        }

        private static void BumpEntityVersion(PropertyInfo versionProperty, T entity)
        {
            object? currentVersion = versionProperty.GetValue(entity);
            if (currentVersion == null)
            {
                return;
            }

            long nextVersion = Convert.ToInt64(currentVersion, CultureInfo.InvariantCulture) + 1;
            Type targetType = versionProperty.PropertyType;
            Type? nullableUnderlying = Nullable.GetUnderlyingType(targetType);
            Type conversionType = nullableUnderlying == null ? targetType : nullableUnderlying;
            versionProperty.SetValue(entity, Convert.ChangeType(nextVersion, conversionType, CultureInfo.InvariantCulture));
        }

        private async Task<List<T>> CollectAsync(string sql, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken)
        {
            List<T> results = new List<T>();
            await foreach (T item in _helper.QueryAsync(sql, _columnNames, MapWithOrdinals, parameters, cancellationToken).ConfigureAwait(false))
            {
                results.Add(item);
            }

            return results;
        }

        private static object ConvertDateTimeOffset(object value)
        {
            if (value is DateTime dateTime)
            {
                if (dateTime.Kind == DateTimeKind.Unspecified)
                {
                    dateTime = DateTime.SpecifyKind(dateTime, DateTimeKind.Utc);
                }

                return new DateTimeOffset(dateTime);
            }

            if (value is string text)
            {
                return DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            }

            return (DateTimeOffset)Convert.ChangeType(value, typeof(DateTimeOffset), CultureInfo.InvariantCulture);
        }

        private static object ConvertEnum(object value, Type underlying)
        {
            if (value is string text)
            {
                return Enum.Parse(underlying, text, true);
            }

            return Enum.ToObject(underlying, value);
        }

        private static object? ConvertJsonSpecialValue(object value, Type underlying)
        {
            if (value is System.Text.Json.JsonDocument jsonDocument)
            {
                if (underlying == typeof(string))
                {
                    System.Text.Json.JsonElement root = jsonDocument.RootElement;
                    return root.ValueKind == System.Text.Json.JsonValueKind.String ? root.GetString() : root.GetRawText();
                }

                return System.Text.Json.JsonSerializer.Deserialize(jsonDocument.RootElement.GetRawText(), underlying);
            }

            System.Text.Json.JsonElement jsonElement = (System.Text.Json.JsonElement)value;
            if (underlying == typeof(string))
            {
                return jsonElement.ValueKind == System.Text.Json.JsonValueKind.String ? jsonElement.GetString() : jsonElement.GetRawText();
            }

            return System.Text.Json.JsonSerializer.Deserialize(jsonElement.GetRawText(), underlying);
        }

        private static object? ConvertNonPrimitiveOrChangeType(object value, Type underlying)
        {
            if (underlying.IsPrimitive || underlying == typeof(string) || underlying == typeof(Guid) || underlying == typeof(decimal) || underlying.IsEnum || underlying.IsArray)
            {
                return Convert.ChangeType(value, underlying, CultureInfo.InvariantCulture);
            }

            if (value is string text)
            {
                object? deserialized = TryDeserializeJson(text, underlying);
                if (deserialized != null)
                {
                    return deserialized;
                }
            }

            return Convert.ChangeType(value, underlying, CultureInfo.InvariantCulture);
        }

        private static object? ConvertSpecialValue(object value, Type underlying)
        {
            if (underlying.IsEnum)
            {
                return ConvertEnum(value, underlying);
            }

            if (underlying == typeof(Guid) && value is string guidText)
            {
                return Guid.Parse(guidText);
            }

            if (underlying == typeof(DateOnly))
            {
                return ConvertToDateOnly(value);
            }

            if (underlying == typeof(DateTimeOffset))
            {
                return ConvertDateTimeOffset(value);
            }

            if (underlying == typeof(DateTime) && value is DateTimeOffset dateTimeOffset)
            {
                return dateTimeOffset.UtcDateTime;
            }

            if (value is System.Text.Json.JsonDocument || value is System.Text.Json.JsonElement)
            {
                return ConvertJsonSpecialValue(value, underlying);
            }

            return null;
        }

        private static DateOnly ConvertToDateOnly(object value)
        {
            if (value is DateOnly dateOnly)
            {
                return dateOnly;
            }

            if (value is DateTime dateTime)
            {
                return DateOnly.FromDateTime(dateTime);
            }

            if (value is string text)
            {
                return DateOnly.Parse(text, CultureInfo.InvariantCulture);
            }

            return (DateOnly)Convert.ChangeType(value, typeof(DateOnly), CultureInfo.InvariantCulture);
        }

        private static object? ConvertValue(object value, Type targetType)
        {
            Type? nullableUnderlying = Nullable.GetUnderlyingType(targetType);
            Type underlying = targetType;
            if (nullableUnderlying != null)
            {
                underlying = nullableUnderlying;
            }

            if (value is DBNull)
            {
                if (nullableUnderlying != null || !targetType.IsValueType)
                {
                    return null;
                }

                throw new InvalidOperationException($"Column value is NULL but property type '{targetType.Name}' is non-nullable.");
            }

            if (underlying.IsInstanceOfType(value))
            {
                return value;
            }

            object? converted = ConvertSpecialValue(value, underlying);
            if (converted != null)
            {
                return converted;
            }

            return ConvertNonPrimitiveOrChangeType(value, underlying);
        }

        private static NpgsqlDbType DbType(Type type)
        {
            Type? nullable = Nullable.GetUnderlyingType(type);
            Type underlying = type;
            if (nullable != null)
            {
                underlying = nullable;
            }

            if (underlying.IsEnum)
            {
                Type enumUnderlying = Enum.GetUnderlyingType(underlying);
                if (TypeMap.TryGetValue(enumUnderlying, out NpgsqlDbType mappedEnumType))
                {
                    return mappedEnumType;
                }

                throw new NotSupportedException($"No PostgreSQL type mapping exists for enum underlying type '{enumUnderlying.FullName}'.");
            }

            if (TypeMap.TryGetValue(underlying, out NpgsqlDbType mappedType))
            {
                return mappedType;
            }

            if (underlying.IsArray)
            {
                Type? elementType = underlying.GetElementType();
                if (elementType != null)
                {
                    NpgsqlDbType elementDbType = DbType(elementType);
                    return (NpgsqlDbType)((int)NpgsqlDbType.Array + (int)elementDbType);
                }
            }

            if (!underlying.IsValueType && underlying != typeof(string))
            {
                return NpgsqlDbType.Jsonb;
            }

            throw new NotSupportedException($"No PostgreSQL type mapping exists for CLR type '{underlying.FullName}'.");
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


        private async Task InsertOneAsync(IPostgreSqlTransaction transaction, T entity, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            (string columnSql, string valueSql, PgParameter[] parameters) = InsertSql(entity);
            string sql;
            if (columnSql.Length == 0)
            {
                sql = $"INSERT INTO {_tableName} DEFAULT VALUES RETURNING {_quotedKeyColumn}";
            }
            else
            {
                sql = $"INSERT INTO {_tableName} ({columnSql}) VALUES ({valueSql}) RETURNING {_quotedKeyColumn}";
            }

            object? key = await transaction.ExecuteScalarAsync<object>(sql, parameters, cancellationToken).ConfigureAwait(false);
            SetKey(entity, key);
            AddLog(LogMessage.Info("Inserted entity", (TableKey, _rawTableName), ("key", _keyProperty.Name)));
        }

        private (string columnSql, string valueSql, PgParameter[] parameters) InsertSql(T entity)
        {
            List<string> columns = new List<string>();
            List<PgParameter> parameters = new List<PgParameter>();
            int index = 0;
            foreach (PropertyInfo column in _columns)
            {
                if (column == _keyProperty && IsDefaultKeyValue(column.GetValue(entity)))
                {
                    continue;
                }

                columns.Add(QuoteColumn(column.Name));
                parameters.Add(ValueParameter(column, "p" + index, column.GetValue(entity)));
                index++;
            }

            return (string.Join(", ", columns), ParameterPlaceholders(parameters.Count), parameters.ToArray());
        }

        private static bool IsDefaultKeyValue(object? value)
        {
            if (value == null)
            {
                return true;
            }

            Type type = value.GetType();
            if (type == typeof(string))
            {
                return string.IsNullOrEmpty((string?)value);
            }

            if (!type.IsValueType)
            {
                return false;
            }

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

            if (underlying == typeof(Guid))
            {
                return ((Guid)value).Equals(Guid.Empty);
            }

            if (!IsNumericType(underlying))
            {
                return false;
            }

            object? defaultValue = Activator.CreateInstance(type);
            return defaultValue != null && value.Equals(defaultValue);
        }

        private static bool IsNumericType(Type type)
        {
            return type == typeof(int) || type == typeof(long) || type == typeof(short)
                || type == typeof(uint) || type == typeof(ulong) || type == typeof(ushort)
                || type == typeof(byte) || type == typeof(sbyte) || type == typeof(decimal);
        }

        private PgParameter KeyParameter(object id, string name = "p0") => ValueParameter(_keyProperty, name, id);

        private T MapWithOrdinals(NpgsqlDataReader reader, int[] ordinals)
        {
            T entity = Activator.CreateInstance<T>();
            for (int i = 0; i < _columns.Count; i++)
            {
                int ordinal = ordinals[i];
                if (ordinal < 0)
                {
                    AddLog(LogMessage.Error($"Column '{_columns[i].Name}' was not found in the result set for table '{_rawTableName}'."));
                    throw new InvalidOperationException($"Column '{_columns[i].Name}' was not found in the result set. Ensure the query includes all required columns.");
                }

                if (reader.IsDBNull(ordinal))
                {
                    Type propertyType = _columns[i].PropertyType;
                    Type? nullableUnderlying = Nullable.GetUnderlyingType(propertyType);
                    if (nullableUnderlying == null && propertyType.IsValueType)
                    {
                        throw new InvalidOperationException($"Column '{_columns[i].Name}' is NULL but property type '{propertyType.Name}' is non-nullable.");
                    }

                    _columns[i].SetValue(entity, null);
                    continue;
                }

                object value = reader.GetValue(ordinal);
                _columns[i].SetValue(entity, ConvertValue(value, _columns[i].PropertyType));
            }

            return entity;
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

        private PropertyInfo? RequireConcurrencyVersion(T entity, bool useConcurrency)
        {
            if (!useConcurrency)
            {
                return null;
            }

            if (!_hasVersion)
            {
                throw new InvalidOperationException($"Type {typeof(T).Name} declares no Version property for concurrency checks.");
            }

            PropertyInfo versionProperty = GetVersionProperty();
            if (versionProperty.GetValue(entity) == null)
            {
                throw new ArgumentException("The entity version must not be null when concurrency is enabled.", nameof(entity));
            }

            return versionProperty;
        }


        private async Task RestoreKeysAndRollbackAsync(List<T> items, object?[] originalKeys, IPostgreSqlTransaction transaction)
        {
            for (int i = 0; i < items.Count; i++)
            {
                _keyProperty.SetValue(items[i], originalKeys[i]);
            }

            try
            {
                await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
            }
            catch (NpgsqlException rollbackEx)
            {
                AddLog(LogMessage.Warning($"AddRangeAsync rollback failed for table '{_rawTableName}'.", rollbackEx));
            }
            catch (InvalidOperationException rollbackEx)
            {
                AddLog(LogMessage.Warning($"AddRangeAsync rollback failed for table '{_rawTableName}'.", rollbackEx));
            }
        }

        private string SelectColumnSql() => string.Join(", ", _columns.Select(p => $"{QuoteColumn(p.Name)} AS {QuoteColumn(p.Name)}"));

        private void SetKey(T entity, object? key)
        {
            if (key == null || key == DBNull.Value)
            {
                return;
            }

            object? converted = ConvertValue(key, _keyProperty.PropertyType);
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

        private static object? TryDeserializeJson(string text, Type underlying)
        {
            try
            {
                return System.Text.Json.JsonSerializer.Deserialize(text, underlying);
            }
            catch (System.Text.Json.JsonException ex)
            {
                AddLog(LogMessage.Warning("Could not deserialize JSON value.", ex));
                return null;
            }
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
