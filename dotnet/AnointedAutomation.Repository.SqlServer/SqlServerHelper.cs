// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Logging;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.SqlServer
{
    /// <summary>
    /// Native Microsoft.Data.SqlClient implementation of <see cref="ISqlServerHelper"/>. All values are
    /// sent as parameters; entity metadata is resolved once per type and every identifier is quoted.
    /// </summary>
    public sealed class SqlServerHelper : ISqlServerHelper
    {
        private const string AndClause = " AND ";
        private const string ParameterPrefix = " = @p";
        private const string WhereClause = " WHERE ";
        private bool _disposed;
        private SqlConnection? _connection;
        private string? _connectionString;
        private SqlTransaction? _transaction;

        /// <summary>
        /// Creates a helper with no connection string. Set <see cref="ConnectionString"/> or open with a
        /// constructor that supplies one before use.
        /// </summary>
        public SqlServerHelper()
        {
        }

        /// <summary>
        /// Creates a helper from a SQL Server connection string.
        /// </summary>
        /// <param name="connectionString">The connection string.</param>
        /// <exception cref="ArgumentNullException"><paramref name="connectionString"/> is null.</exception>
        public SqlServerHelper(string connectionString)
        {
            ArgumentNullException.ThrowIfNull(connectionString);
            ConnectionString = connectionString;
        }

        /// <summary>
        /// Creates a helper from validated connection options. The password is not retained in the helper.
        /// </summary>
        /// <param name="options">The connection options.</param>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> is null.</exception>
        /// <exception cref="ArgumentException">The options are invalid or ambiguous.</exception>
        public SqlServerHelper(SqlServerConnectionOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);
            ConnectionString = SqlServerConnectionString.Build(options);
        }

        /// <summary>
        /// The underlying connection. It is created on first access and opened by the first operation.
        /// </summary>
        /// <exception cref="ObjectDisposedException">The helper has been disposed.</exception>
        /// <exception cref="InvalidOperationException">No connection string has been set.</exception>
        public SqlConnection Connection
        {
            get
            {
                if (_disposed)
                {
                    throw new ObjectDisposedException(nameof(SqlServerHelper));
                }

                if (_connection == null)
                {
                    if (_connectionString == null)
                    {
                        throw new InvalidOperationException("ConnectionString has not been set. Assign ConnectionString or use a constructor that supplies it before using the helper.");
                    }

                    _connection = new SqlConnection(_connectionString);
                }

                return _connection;
            }
        }

        /// <summary>
        /// The connection string in use. Changing it while the connection is open throws.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        /// <exception cref="ObjectDisposedException">The helper has been disposed.</exception>
        /// <exception cref="InvalidOperationException">The connection is open.</exception>
        public string? ConnectionString
        {
            get
            {
                if (_disposed)
                {
                    throw new ObjectDisposedException(nameof(SqlServerHelper));
                }

                if (_connection != null)
                {
                    return _connection.ConnectionString;
                }

                return _connectionString;
            }
            set
            {
                if (_disposed)
                {
                    throw new ObjectDisposedException(nameof(SqlServerHelper));
                }

                ArgumentNullException.ThrowIfNull(value);
                if (_connection != null && _connection.State != ConnectionState.Closed)
                {
                    throw new InvalidOperationException("Cannot change the connection string while the connection is open. Close the helper first.");
                }

                _connectionString = value;
                _connection = null;
            }
        }

        /// <summary>
        /// Returns true when any row matches the filter.
        /// </summary>
        /// <typeparam name="T">The entity type whose table is queried.</typeparam>
        /// <param name="whereSql">The WHERE clause without the leading WHERE keyword, using <c>@p0</c> placeholders, or null.</param>
        /// <param name="parameters">The parameter values, bound positionally to the placeholders.</param>
        /// <returns>True when a row matches.</returns>
        public async Task<bool> AnyAsync<T>(string? whereSql = null, params object?[] parameters) where T : class
        {
            if (parameters == null)
            {
                parameters = Array.Empty<object?>();
            }

            string sql = BuildExistsQuery<T>(whereSql);
            await OpenAsync().ConfigureAwait(false);
            await using SqlCommand command = CreateCommand(sql, parameters);
            await using SqlDataReader reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
            return await reader.ReadAsync().ConfigureAwait(false) && reader.GetInt32(0) == 1;
        }

        /// <summary>
        /// Begins a transaction with the requested isolation level.
        /// </summary>
        /// <param name="isolationLevel">The transaction isolation level.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The active transaction.</returns>
        /// <exception cref="InvalidOperationException">A transaction is already active or the helper is disposed.</exception>
        public async Task<SqlTransaction> BeginTransactionAsync(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken cancellationToken = default)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(SqlServerHelper));
            }

            if (_transaction != null)
            {
                throw new InvalidOperationException("A transaction is already active. Use SaveTransactionAsync to create a savepoint inside the current transaction.");
            }

            await OpenAsync(cancellationToken).ConfigureAwait(false);
            SqlTransaction transaction = (SqlTransaction)await Connection.BeginTransactionAsync(isolationLevel, cancellationToken).ConfigureAwait(false);
            _transaction = transaction;
            return transaction;
        }

        /// <summary>
        /// Closes the underlying connection if it is open. The helper stays reusable.
        /// </summary>
        public void Close()
        {
            if (_disposed || _connection == null)
            {
                return;
            }

            try
            {
                if (_connection.State == ConnectionState.Open)
                {
                    _connection.Close();
                }
            }
            catch (SqlException exception)
            {
                LogMessage.Warning("SqlServerHelper.Close: the connection could not be closed.", exception);
            }
        }

        /// <summary>
        /// Asynchronously closes the underlying connection if it is open. The helper stays reusable.
        /// </summary>
        public Task CloseAsync()
        {
            Close();
            return Task.CompletedTask;
        }

        /// <summary>
        /// Commits the current transaction.
        /// </summary>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <exception cref="InvalidOperationException">There is no active transaction or the helper is disposed.</exception>
        public async Task CommitAsync(CancellationToken cancellationToken = default)
        {
            SqlTransaction? transaction = _transaction;
            if (transaction == null)
            {
                throw new InvalidOperationException("There is no active transaction to commit.");
            }

            try
            {
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (SqlException exception)
            {
                LogMessage.Warning("SqlServerHelper.CommitAsync: the transaction could not be committed.", exception);
                throw;
            }
            finally
            {
                _transaction = null;
                try
                {
                    await transaction.DisposeAsync().ConfigureAwait(false);
                }
                catch (SqlException exception)
                {
                    LogMessage.Warning("SqlServerHelper.CommitAsync: the transaction could not be disposed after commit.", exception);
                }
            }
        }

        /// <summary>
        /// Counts rows matching the optional filter.
        /// </summary>
        /// <typeparam name="T">The entity type whose table is counted.</typeparam>
        /// <param name="whereSql">The WHERE clause without the leading WHERE keyword, using <c>@p0</c> placeholders, or null.</param>
        /// <param name="parameters">The parameter values, bound positionally to the placeholders.</param>
        /// <returns>The number of matching rows.</returns>
        public async Task<int> CountAsync<T>(string? whereSql = null, params object?[] parameters) where T : class
        {
            if (parameters == null)
            {
                parameters = Array.Empty<object?>();
            }

            SqlEntityModel<T> model = SqlEntityModel<T>.Get();
            string sql = "SELECT COUNT(*) FROM " + model.TableName;
            if (!string.IsNullOrWhiteSpace(whereSql))
            {
                sql += WhereClause + whereSql;
            }

            await OpenAsync().ConfigureAwait(false);
            await using SqlCommand command = CreateCommand(sql, parameters);
            await using SqlDataReader reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
            if (!await reader.ReadAsync().ConfigureAwait(false))
            {
                return 0;
            }

            return reader.GetInt32(0);
        }

        /// <summary>
        /// Deletes an entity by its primary key.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="entity">The entity to delete.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>True when a row was deleted.</returns>
        public async Task<bool> DeleteAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class
        {
            ArgumentNullException.ThrowIfNull(entity);
            SqlEntityModel<T> model = SqlEntityModel<T>.Get();
            IReadOnlyList<SqlColumnMapping> keys = model.KeyColumns;
            string where = string.Join(AndClause, keys.Select((mapping, index) =>
                SqlServerIdentifier.Quote(mapping.ColumnName) + ParameterPrefix + index.ToString(CultureInfo.InvariantCulture)));
            object?[] values = keys.Select(mapping => mapping.Property.GetValue(entity)).ToArray();

            await OpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = CreateCommand("DELETE FROM " + model.TableName + WhereClause + where, values);
            int affected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            return affected > 0;
        }

        /// <summary>
        /// Deletes a single-key row by key value.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="keyValue">The primary key value.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>True when a row was deleted.</returns>
        /// <exception cref="InvalidOperationException">The entity type has a composite primary key.</exception>
        public async Task<bool> DeleteAsync<T>(object keyValue, CancellationToken cancellationToken = default) where T : class
        {
            ArgumentNullException.ThrowIfNull(keyValue);
            SqlEntityModel<T> model = SqlEntityModel<T>.Get();
            if (model.KeyColumns.Count != 1)
            {
                throw new InvalidOperationException($"Entity type '{typeof(T).FullName}' has a composite primary key; use DeleteAsync<T>(T entity) instead.");
            }

            SqlColumnMapping key = model.KeyColumns[0];
            await OpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = CreateCommand(
                "DELETE FROM " + model.TableName + WhereClause + SqlServerIdentifier.Quote(key.ColumnName) + ParameterPrefix + "0",
                new object?[] { keyValue });
            int affected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            return affected > 0;
        }

        /// <summary>
        /// Disposes the helper: rolls back and disposes the active transaction, then disposes the connection.
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Asynchronously disposes the helper: rolls back and disposes the active transaction, then disposes the connection.
        /// </summary>
        public async ValueTask DisposeAsync()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            SqlTransaction? transaction = _transaction;
            _transaction = null;
            if (transaction != null)
            {
                try
                {
                    await transaction.RollbackAsync().ConfigureAwait(false);
                }
                catch (SqlException exception)
                {
                    LogMessage.Warning("SqlServerHelper.DisposeAsync: the active transaction could not be rolled back.", exception);
                }

                try
                {
                    await transaction.DisposeAsync().ConfigureAwait(false);
                }
                catch (SqlException exception)
                {
                    LogMessage.Warning("SqlServerHelper.DisposeAsync: the transaction could not be disposed.", exception);
                }
            }

            SqlConnection? connection = _connection;
            _connection = null;
            if (connection != null)
            {
                try
                {
                    await connection.DisposeAsync().ConfigureAwait(false);
                }
                catch (SqlException exception)
                {
                    LogMessage.Warning("SqlServerHelper.DisposeAsync: the connection could not be disposed.", exception);
                }
            }
        }

        /// <summary>
        /// Executes a parameterized non-query statement (INSERT/UPDATE/DELETE/DDL) and returns the rows affected.
        /// </summary>
        /// <param name="sql">The parameterized SQL text using <c>@p0</c>, <c>@p1</c>, ... placeholders.</param>
        /// <param name="parameters">The parameter values, bound positionally to the placeholders.</param>
        /// <returns>The number of rows affected.</returns>
        public async Task<int> ExecuteAsync(string sql, params object?[] parameters)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(sql);
            if (parameters == null)
            {
                parameters = Array.Empty<object?>();
            }

            await OpenAsync().ConfigureAwait(false);
            await using SqlCommand command = CreateCommand(sql, parameters);
            return await command.ExecuteNonQueryAsync().ConfigureAwait(false);
        }

        /// <summary>
        /// Returns true when any row matches the filter.
        /// </summary>
        /// <typeparam name="T">The entity type whose table is queried.</typeparam>
        /// <param name="whereSql">The WHERE clause without the leading WHERE keyword, using <c>@p0</c> placeholders.</param>
        /// <param name="parameters">The parameter values, bound positionally to the placeholders.</param>
        /// <returns>True when a row matches.</returns>
        public async Task<bool> ExistsAsync<T>(string whereSql, params object?[] parameters) where T : class
        {
            if (parameters == null)
            {
                parameters = Array.Empty<object?>();
            }

            string sql = BuildExistsQuery<T>(whereSql);
            await OpenAsync().ConfigureAwait(false);
            await using SqlCommand command = CreateCommand(sql, parameters);
            await using SqlDataReader reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
            return await reader.ReadAsync().ConfigureAwait(false) && reader.GetInt32(0) == 1;
        }

        /// <summary>
        /// Gets a composite-key row by key column name to value.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="keyValues">The key column names mapped to their values.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The entity, or null when not found.</returns>
        /// <exception cref="InvalidOperationException">A key is missing or the query returns more than one row.</exception>
        public async Task<T?> GetAsync<T>(IReadOnlyDictionary<string, object?> keyValues, CancellationToken cancellationToken = default) where T : class
        {
            ArgumentNullException.ThrowIfNull(keyValues);
            SqlEntityModel<T> model = SqlEntityModel<T>.Get();
            List<object?> values = new List<object?>(model.KeyColumns.Count);
            List<string> conditions = new List<string>(model.KeyColumns.Count);
            for (int index = 0; index < model.KeyColumns.Count; index++)
            {
                SqlColumnMapping key = model.KeyColumns[index];
                object? value = ResolveKeyValue(keyValues, key);
                if (value == null)
                {
                    throw new ArgumentException($"The key value for '{key.ColumnName}' cannot be null.", nameof(keyValues));
                }

                values.Add(value);
                conditions.Add(SqlServerIdentifier.Quote(key.ColumnName) + ParameterPrefix + index.ToString(CultureInfo.InvariantCulture));
            }

            string sql = "SELECT * FROM " + model.TableName + WhereClause + string.Join(AndClause, conditions);
            await OpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = CreateCommand(sql, values.ToArray());
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                return null;
            }

            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                throw new InvalidOperationException($"The query for {typeof(T).FullName} returned more than one row for the supplied key values.");
            }

            return MapRow(model, reader);
        }

        /// <summary>
        /// Gets a single-key row by primary key value.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="keyValue">The primary key value.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The entity, or null when not found.</returns>
        /// <exception cref="InvalidOperationException">The entity type has a composite primary key or the query returns more than one row.</exception>
        public async Task<T?> GetByIdAsync<T>(object keyValue, CancellationToken cancellationToken = default) where T : class
        {
            ArgumentNullException.ThrowIfNull(keyValue);
            SqlEntityModel<T> model = SqlEntityModel<T>.Get();
            if (model.KeyColumns.Count != 1)
            {
                throw new InvalidOperationException($"Entity type '{typeof(T).FullName}' has a composite primary key; use GetAsync<T> with the key values instead.");
            }

            SqlColumnMapping key = model.KeyColumns[0];
            string sql = "SELECT * FROM " + model.TableName + WhereClause + SqlServerIdentifier.Quote(key.ColumnName) + ParameterPrefix + "0";
            await OpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = CreateCommand(sql, new object?[] { keyValue });
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                return null;
            }

            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                throw new InvalidOperationException($"The query for {typeof(T).FullName} returned more than one row for key value '{keyValue}'.");
            }

            return MapRow(model, reader);
        }

        /// <summary>
        /// Lists column names for a table.
        /// </summary>
        /// <param name="table">The table name.</param>
        /// <param name="schema">The schema, or null for the default schema.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The column names in ordinal order.</returns>
        public async Task<IReadOnlyList<string>> GetColumnNamesAsync(string table, string? schema = null, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(table);
            string sql = "SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS " +
                "WHERE TABLE_NAME = @p0 AND TABLE_SCHEMA = CASE WHEN @p1 IS NULL THEN SCHEMA_NAME() ELSE @p1 END " +
                "ORDER BY ORDINAL_POSITION";
            await OpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = CreateCommand(sql, new object?[] { table, schema });
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            List<string> columns = new List<string>();
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                columns.Add(reader.GetString(0));
            }

            return columns;
        }

        /// <summary>
        /// Lists table names, optionally scoped to a schema.
        /// </summary>
        /// <param name="schema">The schema, or null for the default schema.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The base table names in name order.</returns>
        public async Task<IReadOnlyList<string>> GetTableNamesAsync(string? schema = null, CancellationToken cancellationToken = default)
        {
            string sql = "SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES " +
                "WHERE TABLE_TYPE = 'BASE TABLE' AND TABLE_SCHEMA = CASE WHEN @p0 IS NULL THEN SCHEMA_NAME() ELSE @p0 END " +
                "ORDER BY TABLE_NAME";
            await OpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = CreateCommand(sql, new object?[] { schema });
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            List<string> tables = new List<string>();
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                tables.Add(reader.GetString(0));
            }

            return tables;
        }

        /// <summary>
        /// Inserts an entity and populates any server-generated identity or rowversion values on it.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="entity">The entity to insert.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The entity with generated values populated.</returns>
        public async Task<T> InsertAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class
        {
            ArgumentNullException.ThrowIfNull(entity);
            SqlEntityModel<T> model = SqlEntityModel<T>.Get();
            List<SqlColumnMapping> writable = model.Columns.Where(mapping => mapping.IsWritable).ToList();
            if (writable.Count == 0)
            {
                throw new InvalidOperationException($"Entity type '{typeof(T).FullName}' has no writable columns to insert.");
            }

            List<SqlColumnMapping> generated = model.Columns.Where(mapping => mapping.IsIdentity || mapping.IsRowversion).ToList();
            string columns = string.Join(", ", writable.Select(mapping => SqlServerIdentifier.Quote(mapping.ColumnName)));
            string parameters = string.Join(", ", Enumerable.Range(0, writable.Count).Select(index => "@p" + index.ToString(CultureInfo.InvariantCulture)));
            string sql = "INSERT INTO " + model.TableName + " (" + columns + ") VALUES (" + parameters + ")";
            if (generated.Count > 0)
            {
                sql += " OUTPUT " + string.Join(", ", generated.Select(mapping => "INSERTED." + SqlServerIdentifier.Quote(mapping.ColumnName)));
            }

            await OpenAsync(cancellationToken).ConfigureAwait(false);
            object?[] values = writable.Select(mapping => mapping.Property.GetValue(entity)).ToArray();
            await using SqlCommand command = CreateCommand(sql, values);
            if (generated.Count == 0)
            {
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                return entity;
            }

            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                throw new InvalidOperationException($"The INSERT into '{model.TableName}' did not return the generated columns.");
            }

            for (int index = 0; index < generated.Count; index++)
            {
                object? value = reader.GetValue(index);
                generated[index].Property.SetValue(entity, value == DBNull.Value ? null : value);
            }

            return entity;
        }

        /// <summary>
        /// Inserts the entity, or updates it by primary key when a row already exists. Backed by the unique
        /// target: try-insert first, then update on unique violation. Returns the entity.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="entity">The entity to insert or update.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The entity with generated values populated.</returns>
        public async Task<T> InsertOrUpdateAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class
        {
            ArgumentNullException.ThrowIfNull(entity);
            try
            {
                await InsertAsync<T>(entity, cancellationToken).ConfigureAwait(false);
                return entity;
            }
            catch (SqlException exception) when (IsUniqueViolation(exception))
            {
                LogMessage.Warning($"SqlServerHelper.InsertOrUpdateAsync: a unique target for {typeof(T).FullName} already exists; updating by the primary key.", exception);
                SqlEntityModel<T> model = SqlEntityModel<T>.Get();
                Dictionary<string, object?> keyValues = new Dictionary<string, object?>(StringComparer.Ordinal);
                foreach (SqlColumnMapping key in model.KeyColumns)
                {
                    keyValues[key.ColumnName] = key.Property.GetValue(entity);
                }

                T? existing = await GetAsync<T>(keyValues, cancellationToken).ConfigureAwait(false);
                if (existing == null)
                {
                    throw new InvalidOperationException($"The row with the primary key for {typeof(T).FullName} disappeared after the unique violation; retry the operation.");
                }

                List<PropertyInfo> writableProperties = model.Columns
                    .Where(mapping => mapping.IsWritable && !mapping.IsKey)
                    .Select(mapping => mapping.Property)
                    .ToList();
                foreach (PropertyInfo property in writableProperties)
                {
                    property.SetValue(existing, property.GetValue(entity));
                }

                bool updated = await UpdateAsync<T>(existing, cancellationToken).ConfigureAwait(false);
                if (!updated)
                {
                    throw new InvalidOperationException($"The row for {typeof(T).FullName} changed concurrently after the unique violation; retry the operation.");
                }

                return existing;
            }
        }

        /// <summary>
        /// Opens the underlying connection.
        /// </summary>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        public async Task OpenAsync(CancellationToken cancellationToken = default)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(SqlServerHelper));
            }

            SqlConnection connection = Connection;
            if (connection.State == ConnectionState.Open)
            {
                return;
            }

            if (connection.State == ConnectionState.Broken)
            {
                await CloseAsync().ConfigureAwait(false);
            }

            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Executes a parameterized query and maps each row.
        /// </summary>
        /// <typeparam name="T">The mapped row type.</typeparam>
        /// <param name="sql">The parameterized SQL text using <c>@p0</c>, <c>@p1</c>, ... placeholders.</param>
        /// <param name="map">Maps a <see cref="SqlDataReader"/> row to <typeparamref name="T"/>.</param>
        /// <param name="parameters">The parameter values, bound positionally to the placeholders.</param>
        /// <returns>The mapped rows.</returns>
        public async Task<List<T>> QueryAsync<T>(string sql, Func<SqlDataReader, T> map, params object?[] parameters)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(sql);
            ArgumentNullException.ThrowIfNull(map);
            if (parameters == null)
            {
                parameters = Array.Empty<object?>();
            }

            await OpenAsync().ConfigureAwait(false);
            await using SqlCommand command = CreateCommand(sql, parameters);
            await using SqlDataReader reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
            List<T> rows = new List<T>();
            while (await reader.ReadAsync().ConfigureAwait(false))
            {
                rows.Add(map(reader));
            }

            return rows;
        }

        /// <summary>
        /// Rolls back the current transaction.
        /// </summary>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <exception cref="InvalidOperationException">There is no active transaction or the helper is disposed.</exception>
        public async Task RollbackAsync(CancellationToken cancellationToken = default)
        {
            SqlTransaction? transaction = _transaction;
            if (transaction == null)
            {
                throw new InvalidOperationException("There is no active transaction to roll back.");
            }

            try
            {
                await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (SqlException exception)
            {
                LogMessage.Warning("SqlServerHelper.RollbackAsync: the transaction could not be rolled back.", exception);
                throw;
            }
            finally
            {
                _transaction = null;
                try
                {
                    await transaction.DisposeAsync().ConfigureAwait(false);
                }
                catch (SqlException exception)
                {
                    LogMessage.Warning("SqlServerHelper.RollbackAsync: the transaction could not be disposed after rollback.", exception);
                }
            }
        }

        /// <summary>
        /// Rolls back to an explicit named savepoint without ending the transaction.
        /// </summary>
        /// <param name="savepointName">The savepoint name.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <exception cref="InvalidOperationException">There is no active transaction or the helper is disposed.</exception>
        public Task RollbackToSavepointAsync(string savepointName, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(savepointName))
            {
                throw new ArgumentException("The savepoint name must not be empty or whitespace.", nameof(savepointName));
            }

            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(SqlServerHelper));
            }

            SqlTransaction? transaction = _transaction;
            if (transaction == null)
            {
                throw new InvalidOperationException("There is no active transaction; call BeginTransactionAsync first.");
            }

            transaction.Rollback(savepointName);
            return Task.CompletedTask;
        }

        /// <summary>
        /// Creates an explicit named savepoint within the current transaction.
        /// </summary>
        /// <param name="savepointName">The savepoint name.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <exception cref="InvalidOperationException">There is no active transaction or the helper is disposed.</exception>
        public Task SaveTransactionAsync(string savepointName, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(savepointName))
            {
                throw new ArgumentException("The savepoint name must not be empty or whitespace.", nameof(savepointName));
            }

            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(SqlServerHelper));
            }

            SqlTransaction? transaction = _transaction;
            if (transaction == null)
            {
                throw new InvalidOperationException("There is no active transaction; call BeginTransactionAsync first.");
            }

            transaction.Save(savepointName);
            return Task.CompletedTask;
        }

        /// <summary>
        /// Streams at most <paramref name="maxRows"/> rows from the first result, disposing the reader at the limit,
        /// on early exit, on cancellation or on mapper failure.
        /// </summary>
        /// <typeparam name="T">The mapped row type.</typeparam>
        /// <param name="sql">The parameterized SQL text using <c>@p0</c>, <c>@p1</c>, ... placeholders.</param>
        /// <param name="map">Maps a <see cref="SqlDataReader"/> row to <typeparamref name="T"/>.</param>
        /// <param name="maxRows">The maximum number of rows to read (positive).</param>
        /// <param name="timeoutSeconds">The command timeout in seconds (positive).</param>
        /// <param name="parameters">The parameter values, bound positionally to the placeholders.</param>
        /// <param name="cancellationToken">The token to cancel streaming.</param>
        /// <returns>An asynchronous sequence of at most <paramref name="maxRows"/> rows.</returns>
        public IAsyncEnumerable<T> StreamAsync<T>(
            string sql,
            Func<SqlDataReader, T> map,
            int maxRows,
            int timeoutSeconds,
            CancellationToken cancellationToken = default,
            params object?[] parameters)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(sql);
            ArgumentNullException.ThrowIfNull(map);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxRows);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(timeoutSeconds);
            if (parameters == null)
            {
                parameters = Array.Empty<object?>();
            }

            return StreamCoreAsync<T>(sql, map, maxRows, timeoutSeconds, cancellationToken, parameters);
        }

        /// <summary>
        /// Tests whether the server is reachable, without logging the connection string.
        /// </summary>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>True when a connection could be opened and <c>SELECT 1</c> returned 1.</returns>
        public async Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(SqlServerHelper));
            }

            if (_connectionString == null && _connection == null)
            {
                throw new InvalidOperationException("ConnectionString has not been set. Assign ConnectionString or use a constructor that supplies it before testing the connection.");
            }

            bool wasOpen = _connection != null && _connection.State == ConnectionState.Open;
            try
            {
                await OpenAsync(cancellationToken).ConfigureAwait(false);
                await using SqlCommand command = Connection.CreateCommand();
                command.CommandText = "SELECT 1";
                object? result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                return Convert.ToInt32(result) == 1;
            }
            catch (SqlException exception)
            {
                LogMessage.Warning("SqlServerHelper.TestConnectionAsync: the SQL Server connection test failed.", exception);
                return false;
            }
            finally
            {
                if (!wasOpen && _connection != null && _connection.State == ConnectionState.Open)
                {
                    await CloseAsync().ConfigureAwait(false);
                }
            }
        }

        /// <summary>
        /// Inserts an entity and returns false when a unique constraint (primary key or unique target) is
        /// violated, instead of throwing. Used for race-safe try-insert.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="entity">The entity to insert.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>True when the insert succeeded.</returns>
        public async Task<bool> TryInsertAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class
        {
            ArgumentNullException.ThrowIfNull(entity);
            try
            {
                await InsertAsync<T>(entity, cancellationToken).ConfigureAwait(false);
                return true;
            }
            catch (SqlException exception) when (IsUniqueViolation(exception))
            {
                LogMessage.Warning($"SqlServerHelper.TryInsertAsync: a unique constraint was violated while inserting {typeof(T).FullName}.", exception);
                return false;
            }
        }

        /// <summary>
        /// Updates an entity by its primary key. Returns false when no row matches (not found) or when the
        /// rowversion concurrency token changed (optimistic concurrency failure).
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="entity">The entity with updated values.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>True when exactly one row was updated.</returns>
        public async Task<bool> UpdateAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class
        {
            ArgumentNullException.ThrowIfNull(entity);
            SqlEntityModel<T> model = SqlEntityModel<T>.Get();
            List<SqlColumnMapping> setters = model.Columns.Where(mapping => mapping.IsWritable && !mapping.IsKey).ToList();
            if (setters.Count == 0)
            {
                throw new InvalidOperationException($"Entity type '{typeof(T).FullName}' has no writable non-key columns to update.");
            }

            List<object?> values = new List<object?>(setters.Count + model.KeyColumns.Count + (model.RowversionColumn == null ? 0 : 1));
            List<string> assignments = new List<string>(setters.Count);
            for (int index = 0; index < setters.Count; index++)
            {
                assignments.Add(SqlServerIdentifier.Quote(setters[index].ColumnName) + ParameterPrefix + index.ToString(CultureInfo.InvariantCulture));
                values.Add(setters[index].Property.GetValue(entity));
            }

            int parameterIndex = setters.Count;
            string where = string.Join(AndClause, model.KeyColumns.Select((mapping, index) =>
                SqlServerIdentifier.Quote(mapping.ColumnName) + ParameterPrefix + (parameterIndex + index).ToString(CultureInfo.InvariantCulture)));
            foreach (SqlColumnMapping key in model.KeyColumns)
            {
                values.Add(key.Property.GetValue(entity));
            }

            parameterIndex += model.KeyColumns.Count;
            if (model.RowversionColumn != null)
            {
                object? rowversion = model.RowversionColumn.Property.GetValue(entity);
                if (rowversion == null || rowversion == DBNull.Value)
                {
                    throw new InvalidOperationException($"The entity for {typeof(T).FullName} has no rowversion value for '{model.RowversionColumn.ColumnName}'. Load the row before updating it for optimistic concurrency.");
                }

                where += AndClause + SqlServerIdentifier.Quote(model.RowversionColumn.ColumnName) + ParameterPrefix + parameterIndex.ToString(CultureInfo.InvariantCulture);
                values.Add(rowversion);
            }

            string sql = "UPDATE " + model.TableName + " SET " + string.Join(", ", assignments) + WhereClause + where;
            await OpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = CreateCommand(sql, values.ToArray());
            int affected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            return affected == 1;
        }

        internal static T MapEntityRow<T>(SqlEntityModel<T> model, SqlDataReader reader) where T : class
        {
            return MapRow(model, reader);
        }

        private static string BuildExistsQuery<T>(string? whereSql) where T : class
        {
            SqlEntityModel<T> model = SqlEntityModel<T>.Get();
            string sql = "SELECT CASE WHEN EXISTS (SELECT 1 FROM " + model.TableName;
            if (!string.IsNullOrWhiteSpace(whereSql))
            {
                sql += WhereClause + whereSql;
            }

            return sql + ") THEN 1 ELSE 0 END";
        }

        private SqlCommand CreateCommand(string sql, object?[] parameters)
        {
            SqlCommand command = Connection.CreateCommand();
            command.CommandText = sql;
            if (_transaction != null)
            {
                command.Transaction = _transaction;
            }

            SqlServerParameters.Bind(command, parameters);
            return command;
        }

        private static string DescribeOwner(PropertyInfo property)
        {
            Type? declaringType = property.DeclaringType;
            if (declaringType == null)
            {
                return property.Name;
            }

            return declaringType.FullName + "." + property.Name;
        }

        private void Dispose(bool disposing)
        {
            if (!disposing || _disposed)
            {
                return;
            }

            _disposed = true;
            SqlTransaction? transaction = _transaction;
            _transaction = null;
            if (transaction != null)
            {
                try
                {
                    transaction.Rollback();
                }
                catch (SqlException exception)
                {
                    LogMessage.Warning("SqlServerHelper.Dispose: the active transaction could not be rolled back.", exception);
                }

                try
                {
                    transaction.Dispose();
                }
                catch (SqlException exception)
                {
                    LogMessage.Warning("SqlServerHelper.Dispose: the transaction could not be disposed.", exception);
                }
            }

            SqlConnection? connection = _connection;
            _connection = null;
            if (connection != null)
            {
                try
                {
                    connection.Dispose();
                }
                catch (SqlException exception)
                {
                    LogMessage.Warning("SqlServerHelper.Dispose: the connection could not be disposed.", exception);
                }
            }
        }

        private static bool IsUniqueViolation(SqlException exception)
        {
            for (SqlException? current = exception; current != null; current = current.InnerException as SqlException)
            {
                if (current.Number == 2627 || current.Number == 2601)
                {
                    return true;
                }
            }

            return false;
        }

        private static T MapRow<T>(SqlEntityModel<T> model, SqlDataReader reader) where T : class
        {
            T entity = Activator.CreateInstance<T>() ?? throw new InvalidOperationException($"Cannot create an instance of '{typeof(T).Name}'.");
            Dictionary<string, int> ordinals = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int index = 0; index < reader.FieldCount; index++)
            {
                ordinals[reader.GetName(index)] = index;
            }

            foreach (SqlColumnMapping column in model.Columns)
            {
                if (!ordinals.TryGetValue(column.ColumnName, out int ordinal))
                {
                    throw new InvalidOperationException($"The query result does not contain the mapped column '{column.ColumnName}' for entity type '{typeof(T).FullName}'.");
                }

                object? value = reader.IsDBNull(ordinal) ? null : reader.GetValue(ordinal);
                column.Property.SetValue(entity, value);
            }

            return entity;
        }

        private static object? ResolveKeyValue(IReadOnlyDictionary<string, object?> keyValues, SqlColumnMapping key)
        {
            if (keyValues.TryGetValue(key.ColumnName, out object? value))
            {
                return value;
            }

            if (keyValues.TryGetValue(key.Property.Name, out value))
            {
                return value;
            }

            throw new InvalidOperationException($"The key values are missing '{key.ColumnName}' (or '{key.Property.Name}') for entity type '{DescribeOwner(key.Property)}'.");
        }

        private async IAsyncEnumerable<T> StreamCoreAsync<T>(
            string sql,
            Func<SqlDataReader, T> map,
            int maxRows,
            int timeoutSeconds,
            [EnumeratorCancellation] CancellationToken cancellationToken,
            object?[] parameters)
        {
            await OpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = CreateCommand(sql, parameters);
            command.CommandTimeout = timeoutSeconds;
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            for (int index = 0; index < maxRows; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    yield break;
                }

                yield return map(reader);
            }
        }
    }
}