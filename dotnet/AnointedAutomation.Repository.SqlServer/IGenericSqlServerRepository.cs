// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.SqlServer
{
    /// <summary>
    /// Generic typed repository over <see cref="ISqlServerHelper"/>. It resolves the entity's table and columns
    /// once, then exposes CRUD, existence/count, stable paging and bounded streaming. The caller owns and
    /// disposes the helper.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    public interface IGenericSqlServerRepository<T> where T : class
    {
        /// <summary>
        /// Returns true when any row matches the optional filter.
        /// </summary>
        /// <param name="whereSql">The WHERE clause without the leading WHERE keyword, or null.</param>
        /// <param name="parameters">The parameter values, bound positionally to the placeholders.</param>
        /// <returns>True when a row matches.</returns>
        Task<bool> AnyAsync(string? whereSql = null, params object?[] parameters);

        /// <summary>
        /// Counts rows matching the optional filter.
        /// </summary>
        /// <param name="whereSql">The WHERE clause without the leading WHERE keyword, or null.</param>
        /// <param name="parameters">The parameter values, bound positionally to the placeholders.</param>
        /// <returns>The matching row count.</returns>
        Task<int> CountAsync(string? whereSql = null, params object?[] parameters);

        /// <summary>
        /// Deletes an entity by its primary key.
        /// </summary>
        /// <param name="entity">The entity to delete.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>True when a row was deleted.</returns>
        Task<bool> DeleteAsync(T entity, CancellationToken cancellationToken = default);

        /// <summary>
        /// Deletes a single-key row by key value.
        /// </summary>
        /// <param name="keyValue">The primary key value.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>True when a row was deleted.</returns>
        Task<bool> DeleteAsync(object keyValue, CancellationToken cancellationToken = default);

        /// <summary>
        /// Returns true when any row matches the required filter.
        /// </summary>
        /// <param name="whereSql">The WHERE clause without the leading WHERE keyword.</param>
        /// <param name="parameters">The parameter values, bound positionally to the placeholders.</param>
        /// <returns>True when a row matches.</returns>
        Task<bool> ExistsAsync(string whereSql, params object?[] parameters);

        /// <summary>
        /// Gets a row by composite key column names mapped to values.
        /// </summary>
        /// <param name="keyValues">The key column names (or property names) mapped to their values.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The entity, or null when no row matches.</returns>
        Task<T?> GetAsync(IReadOnlyDictionary<string, object?> keyValues, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets a row by its single-column primary key.
        /// </summary>
        /// <param name="keyValue">The primary key value.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The entity, or null when no row matches.</returns>
        Task<T?> GetByIdAsync(object keyValue, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lists column names for a table.
        /// </summary>
        /// <param name="table">The table name.</param>
        /// <param name="schema">The schema, or null for the default schema.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The column names in ordinal order.</returns>
        Task<IReadOnlyList<string>> GetColumnNamesAsync(string table, string? schema = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the next page using keyset paging on a single column, which stays stable when rows are inserted.
        /// The orderBy column must uniquely identify a row (for example a single-column primary key); otherwise
        /// <see cref="System.ArgumentException"/> is thrown because one boundary value cannot position among duplicates.
        /// </summary>
        /// <param name="whereSql">The WHERE clause without the leading WHERE keyword, or null.</param>
        /// <param name="orderBy">The single column to page by.</param>
        /// <param name="descending">True to page descending.</param>
        /// <param name="lastValue">The last value of the order column from the previous page.</param>
        /// <param name="take">The maximum number of rows to return (positive).</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <param name="parameters">The parameter values for the WHERE clause, before the keyset parameter.</param>
        /// <returns>The next page.</returns>
        Task<IReadOnlyList<T>> GetPageAfterAsync(
            string? whereSql,
            string orderBy,
            bool descending,
            object? lastValue,
            int take,
            CancellationToken cancellationToken = default,
            params object?[] parameters);

        /// <summary>
        /// Gets a page using a stable ORDER BY and SQL Server OFFSET/FETCH.
        /// </summary>
        /// <param name="whereSql">The WHERE clause without the leading WHERE keyword, or null.</param>
        /// <param name="orderBy">The single column to order by.</param>
        /// <param name="descending">True to order descending.</param>
        /// <param name="skip">The number of rows to skip (non-negative).</param>
        /// <param name="take">The maximum number of rows to return (positive).</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <param name="parameters">The parameter values for the WHERE clause, before the paging parameters.</param>
        /// <returns>The requested page.</returns>
        Task<IReadOnlyList<T>> GetPagedAsync(
            string? whereSql,
            string orderBy,
            bool descending,
            int skip,
            int take,
            CancellationToken cancellationToken = default,
            params object?[] parameters);

        /// <summary>
        /// Lists base table names, optionally scoped to a schema.
        /// </summary>
        /// <param name="schema">The schema, or null for the default schema.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The table names in name order.</returns>
        Task<IReadOnlyList<string>> GetTableNamesAsync(string? schema = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Inserts an entity and populates server-generated identity and rowversion values.
        /// </summary>
        /// <param name="entity">The entity to insert.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The inserted entity.</returns>
        Task<T> InsertAsync(T entity, CancellationToken cancellationToken = default);

        /// <summary>
        /// Inserts the entity, or updates it by primary key when a unique target already exists.
        /// </summary>
        /// <param name="entity">The entity to insert or update.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The inserted or updated entity.</returns>
        Task<T> InsertOrUpdateAsync(T entity, CancellationToken cancellationToken = default);

        /// <summary>
        /// Streams at most maxRows rows from a stable ordered query, disposing the reader on early exit or cancellation.
        /// </summary>
        /// <param name="whereSql">The WHERE clause without the leading WHERE keyword, or null.</param>
        /// <param name="orderBy">The single column to order by.</param>
        /// <param name="maxRows">The maximum number of rows to read (positive).</param>
        /// <param name="timeoutSeconds">The command timeout in seconds (positive).</param>
        /// <param name="cancellationToken">The token to cancel streaming.</param>
        /// <param name="parameters">The parameter values for the WHERE clause.</param>
        /// <returns>The streamed rows.</returns>
        IAsyncEnumerable<T> StreamAsync(
            string? whereSql,
            string orderBy,
            int maxRows,
            int timeoutSeconds,
            CancellationToken cancellationToken = default,
            params object?[] parameters);

        /// <summary>
        /// Inserts an entity and returns false when a unique constraint is violated, instead of throwing.
        /// </summary>
        /// <param name="entity">The entity to insert.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>True when the insert succeeded.</returns>
        Task<bool> TryInsertAsync(T entity, CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates an entity by its primary key and rowversion when the entity has one.
        /// </summary>
        /// <param name="entity">The entity with updated values.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>True when exactly one row was updated; false when the row is missing or the rowversion changed.</returns>
        Task<bool> UpdateAsync(T entity, CancellationToken cancellationToken = default);
    }
}