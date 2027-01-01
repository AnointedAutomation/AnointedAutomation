// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.SqlServer
{
    /// <summary>
    /// Native Microsoft.Data.SqlClient helper for SQL Server. All values are sent as parameters;
    /// command text is never interpolated with untrusted input.
    /// </summary>
    public interface ISqlServerHelper : IDisposable, IAsyncDisposable
    {
        /// <summary>
        /// The underlying connection, opened lazily on first use.
        /// </summary>
        Microsoft.Data.SqlClient.SqlConnection Connection { get; }

        /// <summary>
        /// The connection string in use. May be null until set.
        /// </summary>
        string? ConnectionString { get; set; }

        /// <summary>
        /// Returns true when any row matches the optional filter.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="whereSql">The WHERE clause without the leading WHERE keyword, using <c>@p0</c> placeholders, or null.</param>
        /// <param name="parameters">The parameter values, bound positionally to the placeholders.</param>
        Task<bool> AnyAsync<T>(string? whereSql = null, params object?[] parameters) where T : class;

        /// <summary>
        /// Begins a transaction with the requested isolation level.
        /// </summary>
        /// <param name="isolationLevel">The transaction isolation level.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        Task<Microsoft.Data.SqlClient.SqlTransaction> BeginTransactionAsync(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken cancellationToken = default);

        /// <summary>
        /// Closes the underlying connection if it is open.
        /// </summary>
        void Close();

        /// <summary>
        /// Commits the current transaction.
        /// </summary>
        Task CommitAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Counts rows matching the optional filter.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="whereSql">The WHERE clause without the leading WHERE keyword, using <c>@p0</c> placeholders, or null.</param>
        /// <param name="parameters">The parameter values, bound positionally to the placeholders.</param>
        Task<int> CountAsync<T>(string? whereSql = null, params object?[] parameters) where T : class;

        /// <summary>
        /// Deletes an entity by its primary key.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="entity">The entity to delete.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>True when a row was deleted.</returns>
        Task<bool> DeleteAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class;

        /// <summary>
        /// Deletes a single-key row by key value.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="keyValue">The primary key value.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>True when a row was deleted.</returns>
        Task<bool> DeleteAsync<T>(object keyValue, CancellationToken cancellationToken = default) where T : class;

        /// <summary>
        /// Executes a parameterized non-query statement (INSERT/UPDATE/DELETE/DDL) and returns the rows affected.
        /// </summary>
        /// <param name="sql">The parameterized SQL text using <c>@p0</c>, <c>@p1</c>, ... placeholders.</param>
        /// <param name="parameters">The parameter values, bound positionally to the placeholders.</param>
        Task<int> ExecuteAsync(string sql, params object?[] parameters);

        /// <summary>
        /// Returns true when any row matches the filter.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="whereSql">The WHERE clause without the leading WHERE keyword, using <c>@p0</c> placeholders.</param>
        /// <param name="parameters">The parameter values, bound positionally to the placeholders.</param>
        Task<bool> ExistsAsync<T>(string whereSql, params object?[] parameters) where T : class;

        /// <summary>
        /// Gets a composite-key row by key column name to value.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="keyValues">The key column names mapped to their values.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The entity, or null when not found.</returns>
        Task<T?> GetAsync<T>(IReadOnlyDictionary<string, object?> keyValues, CancellationToken cancellationToken = default) where T : class;

        /// <summary>
        /// Gets a single-key row by primary key value.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="keyValue">The primary key value.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The entity, or null when not found.</returns>
        Task<T?> GetByIdAsync<T>(object keyValue, CancellationToken cancellationToken = default) where T : class;

        /// <summary>
        /// Lists column names for a table.
        /// </summary>
        /// <param name="table">The table name.</param>
        /// <param name="schema">The schema, or null for the default schema.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        Task<IReadOnlyList<string>> GetColumnNamesAsync(string table, string? schema = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lists table names, optionally scoped to a schema.
        /// </summary>
        /// <param name="schema">The schema, or null for the default schema.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        Task<IReadOnlyList<string>> GetTableNamesAsync(string? schema = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Inserts an entity and populates any server-generated identity or rowversion values on it.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="entity">The entity to insert.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The entity with generated values populated.</returns>
        Task<T> InsertAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class;

        /// <summary>
        /// Inserts the entity, or updates it by primary key when a row already exists. Backed by the unique
        /// target: try-insert first, then update on unique violation. Returns the entity.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="entity">The entity to insert or update.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The entity with any generated values populated.</returns>
        Task<T> InsertOrUpdateAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class;

        /// <summary>
        /// Opens the underlying connection.
        /// </summary>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        Task OpenAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Executes a parameterized query and maps each row.
        /// </summary>
        /// <typeparam name="T">The mapped row type.</typeparam>
        /// <param name="sql">The parameterized SQL text using <c>@p0</c>, <c>@p1</c>, ... placeholders.</param>
        /// <param name="map">Maps a <see cref="Microsoft.Data.SqlClient.SqlDataReader"/> row to <typeparamref name="T"/>.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <param name="parameters">The parameter values, bound positionally to the placeholders.</param>
        Task<List<T>> QueryAsync<T>(string sql, Func<Microsoft.Data.SqlClient.SqlDataReader, T> map, CancellationToken cancellationToken = default, params object?[] parameters);

        /// <summary>
        /// Rolls back the current transaction.
        /// </summary>
        Task RollbackAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Rolls back to an explicit named savepoint without ending the transaction.
        /// </summary>
        /// <param name="savepointName">The savepoint name.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        Task RollbackToSavepointAsync(string savepointName, CancellationToken cancellationToken = default);

        /// <summary>
        /// Creates an explicit named savepoint within the current transaction.
        /// </summary>
        /// <param name="savepointName">The savepoint name.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        Task SaveTransactionAsync(string savepointName, CancellationToken cancellationToken = default);

        /// <summary>
        /// Streams at most <paramref name="maxRows"/> rows from the first result, disposing the reader at the limit,
        /// on early exit, on cancellation or on mapper failure.
        /// </summary>
        /// <typeparam name="T">The mapped row type.</typeparam>
        /// <param name="sql">The parameterized SQL text using <c>@p0</c>, <c>@p1</c>, ... placeholders.</param>
        /// <param name="map">Maps a <see cref="Microsoft.Data.SqlClient.SqlDataReader"/> row to <typeparamref name="T"/>.</param>
        /// <param name="maxRows">The maximum number of rows to read (positive).</param>
        /// <param name="timeoutSeconds">The command timeout in seconds (positive).</param>
        /// <param name="parameters">The parameter values, bound positionally to the placeholders.</param>
        /// <param name="cancellationToken">The token to cancel streaming.</param>
        IAsyncEnumerable<T> StreamAsync<T>(string sql, Func<Microsoft.Data.SqlClient.SqlDataReader, T> map, int maxRows, int timeoutSeconds, CancellationToken cancellationToken = default, params object?[] parameters);

        /// <summary>
        /// Tests whether the server is reachable, without logging the connection string.
        /// </summary>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>True when a connection could be opened.</returns>
        Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Inserts an entity and returns false when a unique constraint (primary key or unique target) is
        /// violated, instead of throwing. Used for race-safe try-insert.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="entity">The entity to insert.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>True when the insert succeeded.</returns>
        Task<bool> TryInsertAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class;

        /// <summary>
        /// Updates an entity by its primary key. Returns false when no row matches (not found) or when the
        /// rowversion concurrency token changed (optimistic concurrency failure).
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="entity">The entity with updated values.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>True when exactly one row was updated.</returns>
        Task<bool> UpdateAsync<T>(T entity, CancellationToken cancellationToken = default) where T : class;
    }
}