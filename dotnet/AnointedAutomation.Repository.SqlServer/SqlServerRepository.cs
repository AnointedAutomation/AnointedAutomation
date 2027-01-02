// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.SqlServer
{
    /// <summary>
    /// Generic typed repository over <see cref="ISqlServerHelper"/>. It builds SQL from the cached entity model,
    /// quotes every identifier and binds every value as a parameter. The caller owns and disposes the helper.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    public sealed class SqlServerRepository<T> : IGenericSqlServerRepository<T> where T : class
    {

        private const string AaDuplicateLiteral1 = " ORDER BY ";
        private const string AndSeparator = " AND ";
        private const string WhereSeparator = " WHERE ";
        private readonly ISqlServerHelper _helper;
        private readonly SqlEntityModel<T> _model;

        /// <summary>
        /// Creates a repository over an existing helper. The repository does not dispose the helper.
        /// </summary>
        /// <param name="helper">The helper to use.</param>
        /// <exception cref="ArgumentNullException"><paramref name="helper"/> is null.</exception>
        public SqlServerRepository(ISqlServerHelper helper)
        {
            ArgumentNullException.ThrowIfNull(helper);
            _helper = helper;
            _model = SqlEntityModel<T>.Get();
        }

        /// <summary>
        /// Returns true when any row matches the optional filter.
        /// </summary>
        /// <param name="whereSql">The WHERE clause without the leading WHERE keyword, or null.</param>
        /// <param name="parameters">The parameter values, bound positionally to the placeholders.</param>
        /// <returns>True when a row matches.</returns>
        public Task<bool> AnyAsync(string? whereSql = null, params object?[] parameters)
        {
            return _helper.AnyAsync<T>(whereSql, parameters);
        }

        /// <summary>
        /// Counts rows matching the optional filter.
        /// </summary>
        /// <param name="whereSql">The WHERE clause without the leading WHERE keyword, or null.</param>
        /// <param name="parameters">The parameter values, bound positionally to the placeholders.</param>
        /// <returns>The matching row count.</returns>
        public Task<int> CountAsync(string? whereSql = null, params object?[] parameters)
        {
            return _helper.CountAsync<T>(whereSql, parameters);
        }

        /// <summary>
        /// Deletes an entity by its primary key.
        /// </summary>
        /// <param name="entity">The entity to delete.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>True when a row was deleted.</returns>
        public Task<bool> DeleteAsync(T entity, CancellationToken cancellationToken = default)
        {
            return _helper.DeleteAsync<T>(entity, cancellationToken);
        }

        /// <summary>
        /// Deletes a single-key row by key value.
        /// </summary>
        /// <param name="keyValue">The primary key value.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>True when a row was deleted.</returns>
        public Task<bool> DeleteAsync(object keyValue, CancellationToken cancellationToken = default)
        {
            return _helper.DeleteAsync<T>(keyValue, cancellationToken);
        }

        /// <summary>
        /// Returns true when any row matches the required filter.
        /// </summary>
        /// <param name="whereSql">The WHERE clause without the leading WHERE keyword.</param>
        /// <param name="parameters">The parameter values, bound positionally to the placeholders.</param>
        /// <returns>True when a row matches.</returns>
        public Task<bool> ExistsAsync(string whereSql, params object?[] parameters)
        {
            return _helper.ExistsAsync<T>(whereSql, parameters);
        }

        /// <summary>
        /// Gets a row by composite key column names mapped to values.
        /// </summary>
        /// <param name="keyValues">The key column names (or property names) mapped to their values.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The entity, or null when no row matches.</returns>
        public Task<T?> GetAsync(IReadOnlyDictionary<string, object?> keyValues, CancellationToken cancellationToken = default)
        {
            return _helper.GetAsync<T>(keyValues, cancellationToken);
        }

        /// <summary>
        /// Gets a row by its single-column primary key.
        /// </summary>
        /// <param name="keyValue">The primary key value.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The entity, or null when no row matches.</returns>
        public Task<T?> GetByIdAsync(object keyValue, CancellationToken cancellationToken = default)
        {
            return _helper.GetByIdAsync<T>(keyValue, cancellationToken);
        }

        /// <summary>
        /// Lists column names for a table.
        /// </summary>
        /// <param name="table">The table name.</param>
        /// <param name="schema">The schema, or null for the default schema.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The column names in ordinal order.</returns>
        public Task<IReadOnlyList<string>> GetColumnNamesAsync(string table, string? schema = null, CancellationToken cancellationToken = default)
        {
            return _helper.GetColumnNamesAsync(table, schema, cancellationToken);
        }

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
        public async Task<IReadOnlyList<T>> GetPageAfterAsync(
            string? whereSql,
            string orderBy,
            bool descending,
            object? lastValue,
            int take,
            CancellationToken cancellationToken = default,
            params object?[] parameters)
        {
            ValidateOrderBy(orderBy);
            if (TieBreakerColumns(orderBy).Count > 0)
            {
                throw new ArgumentException("Keyset paging requires an orderBy column that uniquely identifies a row; the model's primary key contains additional columns.", nameof(orderBy));
            }

            if (lastValue == null)
            {
                throw new ArgumentException("The keyset lastValue must not be null.", nameof(lastValue));
            }

            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(take);
            if (parameters == null)
            {
                parameters = Array.Empty<object?>();
            }

            List<object?> values = new List<object?>(parameters.Length + 2);
            values.AddRange(parameters);
            string sql = $"SELECT * FROM {_model.TableName}";
            string conjunction;
            if (!string.IsNullOrWhiteSpace(whereSql))
            {
                sql += WhereSeparator + whereSql;
                conjunction = AndSeparator;
            }
            else
            {
                sql += WhereSeparator;
                conjunction = string.Empty;
            }

            string directionText = descending ? " DESC" : " ASC";
            int lastValueIndex = values.Count;
            sql += conjunction + SqlServerIdentifier.Quote(orderBy) + (descending ? " < " : " > ") + "@p" + lastValueIndex.ToString(CultureInfo.InvariantCulture);
            values.Add(lastValue);
            sql += AaDuplicateLiteral1 + SqlServerIdentifier.Quote(orderBy) + directionText;
            string keysetTieBreakers = string.Join(", ", TieBreakerColumns(orderBy).Select(column => SqlServerIdentifier.Quote(column) + directionText));
            if (!string.IsNullOrEmpty(keysetTieBreakers))
            {
                sql += ", " + keysetTieBreakers;
            }

            sql += " OFFSET 0 ROWS FETCH NEXT @p" + values.Count.ToString(CultureInfo.InvariantCulture) + " ROWS ONLY";
            values.Add(take);
            List<T> rows = await _helper.QueryAsync<T>(sql, reader => MapEntity(reader), cancellationToken, values.ToArray()).ConfigureAwait(false);
            return rows;
        }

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
        public async Task<IReadOnlyList<T>> GetPagedAsync(
            string? whereSql,
            string orderBy,
            bool descending,
            int skip,
            int take,
            CancellationToken cancellationToken = default,
            params object?[] parameters)
        {
            ValidateOrderBy(orderBy);
            ArgumentOutOfRangeException.ThrowIfNegative(skip);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(take);
            if (parameters == null)
            {
                parameters = Array.Empty<object?>();
            }

            List<object?> values = new List<object?>(parameters.Length + 2);
            values.AddRange(parameters);
            string sql = $"SELECT * FROM {_model.TableName}";
            if (!string.IsNullOrWhiteSpace(whereSql))
            {
                sql += WhereSeparator + whereSql;
            }

            string pagedDirectionText = descending ? " DESC" : " ASC";
            sql += AaDuplicateLiteral1 + SqlServerIdentifier.Quote(orderBy) + pagedDirectionText;
            string pagedTieBreakers = string.Join(", ", TieBreakerColumns(orderBy).Select(column => SqlServerIdentifier.Quote(column) + pagedDirectionText));
            if (!string.IsNullOrEmpty(pagedTieBreakers))
            {
                sql += ", " + pagedTieBreakers;
            }

            sql += " OFFSET @p" + values.Count.ToString(CultureInfo.InvariantCulture) +
                " ROWS FETCH NEXT @p" + (values.Count + 1).ToString(CultureInfo.InvariantCulture) + " ROWS ONLY";
            values.Add(skip);
            values.Add(take);
            List<T> rows = await _helper.QueryAsync<T>(sql, reader => MapEntity(reader), cancellationToken, values.ToArray()).ConfigureAwait(false);
            return rows;
        }

        /// <summary>
        /// Lists base table names, optionally scoped to a schema.
        /// </summary>
        /// <param name="schema">The schema, or null for the default schema.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The table names in name order.</returns>
        public Task<IReadOnlyList<string>> GetTableNamesAsync(string? schema = null, CancellationToken cancellationToken = default)
        {
            return _helper.GetTableNamesAsync(schema, cancellationToken);
        }

        /// <summary>
        /// Inserts an entity and populates server-generated identity and rowversion values.
        /// </summary>
        /// <param name="entity">The entity to insert.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The inserted entity.</returns>
        public Task<T> InsertAsync(T entity, CancellationToken cancellationToken = default)
        {
            return _helper.InsertAsync<T>(entity, cancellationToken);
        }

        /// <summary>
        /// Inserts the entity, or updates it by primary key when a unique target already exists.
        /// </summary>
        /// <param name="entity">The entity to insert or update.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>The inserted or updated entity.</returns>
        public Task<T> InsertOrUpdateAsync(T entity, CancellationToken cancellationToken = default)
        {
            return _helper.InsertOrUpdateAsync<T>(entity, cancellationToken);
        }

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
        public IAsyncEnumerable<T> StreamAsync(
            string? whereSql,
            string orderBy,
            int maxRows,
            int timeoutSeconds,
            CancellationToken cancellationToken = default,
            params object?[] parameters)
        {
            ValidateOrderBy(orderBy);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxRows);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(timeoutSeconds);
            if (parameters == null)
            {
                parameters = Array.Empty<object?>();
            }

            string sql = $"SELECT * FROM {_model.TableName}";
            if (!string.IsNullOrWhiteSpace(whereSql))
            {
                sql += WhereSeparator + whereSql;
            }

            sql += AaDuplicateLiteral1 + SqlServerIdentifier.Quote(orderBy);
            List<object?> values = new List<object?>(parameters.Length);
            values.AddRange(parameters);
            return _helper.StreamAsync<T>(
                sql,
                reader => MapEntity(reader),
                maxRows,
                timeoutSeconds,
                cancellationToken,
                values.ToArray());
        }

        /// <summary>
        /// Inserts an entity and returns false when a unique constraint is violated, instead of throwing.
        /// </summary>
        /// <param name="entity">The entity to insert.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>True when the insert succeeded.</returns>
        public Task<bool> TryInsertAsync(T entity, CancellationToken cancellationToken = default)
        {
            return _helper.TryInsertAsync<T>(entity, cancellationToken);
        }

        /// <summary>
        /// Updates an entity by its primary key and rowversion when the entity has one.
        /// </summary>
        /// <param name="entity">The entity with updated values.</param>
        /// <param name="cancellationToken">The token to cancel the attempt.</param>
        /// <returns>True when exactly one row was updated; false when the row is missing or the rowversion changed.</returns>
        public Task<bool> UpdateAsync(T entity, CancellationToken cancellationToken = default)
        {
            return _helper.UpdateAsync<T>(entity, cancellationToken);
        }

        private T MapEntity(SqlDataReader reader)
        {
            return SqlServerHelper.MapEntityRow<T>(_model, reader);
        }

        private List<string> TieBreakerColumns(string orderBy)
        {
            return _model.KeyColumns
                .Where(key => !string.Equals(key.ColumnName, orderBy, StringComparison.OrdinalIgnoreCase))
                .Select(key => key.ColumnName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static void ValidateOrderBy(string orderBy)
        {
            if (string.IsNullOrWhiteSpace(orderBy))
            {
                throw new ArgumentException("The orderBy column must not be empty or whitespace.", nameof(orderBy));
            }
        }
    }
}