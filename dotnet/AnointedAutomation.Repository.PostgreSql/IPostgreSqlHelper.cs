// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Npgsql;
using NpgsqlTypes;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.PostgreSql
{
    /// <summary>
    /// A typed parameter bound to a native PostgreSQL command. The value is sent as a parameter,
    /// never concatenated into SQL, so <see cref="DbType"/>/<see cref="NpgsqlDbType"/> controls the
    /// server-side type (numeric precision/scale, UUID, timestamp/timestamptz, bytea, json/jsonb, ...).
    /// </summary>
    public sealed class PgParameter
    {
        /// <summary>
        /// Creates a parameter.
        /// </summary>
        /// <param name="name">The parameter name without the leading <c>@</c>.</param>
        /// <param name="dbType">The server-side type.</param>
        /// <param name="value">The parameter value; null is sent as DBNull.</param>
        /// <param name="size">Optional size for character/binary types.</param>
        /// <param name="precision">Optional precision for numeric/timestamp types.</param>
        /// <param name="scale">Optional scale for numeric types.</param>
        /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="name"/> is empty.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="precision"/> is zero, or <paramref name="scale"/> is greater than <paramref name="precision"/>.</exception>
        public PgParameter(string name, NpgsqlDbType dbType, object? value, int? size = null, byte? precision = null, byte? scale = null)
        {
            ArgumentNullException.ThrowIfNull(name);
            if (name.Length == 0)
            {
                throw new ArgumentException("The parameter name must not be empty.", nameof(name));
            }

            if (precision == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(precision), "Numeric precision must not be zero.");
            }

            if (scale.HasValue && precision.HasValue && scale.Value > precision.Value)
            {
                throw new ArgumentOutOfRangeException(nameof(scale), "Numeric scale must not exceed precision.");
            }

            Name = name;
            DbType = dbType;
            Value = value;
            Size = size;
            Precision = precision;
            Scale = scale;
        }

        /// <summary>The server-side type of the parameter.</summary>
        public NpgsqlDbType DbType { get; }

        /// <summary>The parameter name without the leading <c>@</c>.</summary>
        public string Name { get; }

        /// <summary>Optional precision for numeric/timestamp types.</summary>
        public byte? Precision { get; }

        /// <summary>Optional scale for numeric types.</summary>
        public byte? Scale { get; }

        /// <summary>Optional size for character/binary types.</summary>
        public int? Size { get; }

        /// <summary>The parameter value; null is sent as <see cref="DBNull.Value"/>.</summary>
        public object? Value { get; }
    }

    /// <summary>
    /// A database transaction owned by one connection: commit, rollback, savepoints and rollback to savepoint.
    /// </summary>
    public interface IPostgreSqlTransaction : IAsyncDisposable
    {
        /// <summary>The connection this transaction runs on.</summary>
        NpgsqlConnection Connection { get; }

        /// <summary>Commits the transaction.</summary>
        Task CommitAsync(CancellationToken cancellationToken = default);

        /// <summary>Runs a parameterized non-query (INSERT/UPDATE/DELETE) within this transaction.</summary>
        Task<int> ExecuteNonQueryAsync(string sql, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default);

        /// <summary>Runs a parameterized scalar query within this transaction.</summary>
        Task<T?> ExecuteScalarAsync<T>(string sql, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default);

        /// <summary>Streams rows from a parameterized query within this transaction.</summary>
        IAsyncEnumerable<T> QueryAsync<T>(string sql, Func<NpgsqlDataReader, T> map, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default);

        /// <summary>Returns the first row of a parameterized query within this transaction, or default.</summary>
        Task<T?> QueryFirstOrDefaultAsync<T>(string sql, Func<NpgsqlDataReader, T> map, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default);

        /// <summary>Rolls back the transaction.</summary>
        Task RollbackAsync(CancellationToken cancellationToken = default);

        /// <summary>Rolls back to a named savepoint.</summary>
        Task RollbackToSavepointAsync(string name, CancellationToken cancellationToken = default);

        /// <summary>Creates a named savepoint.</summary>
        Task SavepointAsync(string name, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Native PostgreSQL operations over a thread-safe <see cref="NpgsqlDataSource"/> pool. Every operation opens its own
    /// connection from the pool, so helpers are safe to share and callers never own a connection.
    /// </summary>
    public interface IPostgreSqlHelper
    {
        /// <summary>The connection string this helper was built from (password redacted when described).</summary>
        string ConnectionString { get; }

        /// <summary>The shared, thread-safe data source/pool this helper draws connections from.</summary>
        NpgsqlDataSource DataSource { get; }

        /// <summary>
        /// The default schema used to qualify unqualified table identifiers.
        /// Null leaves PostgreSQL's default (<c>public</c>) resolution in place.
        /// </summary>
        string? Schema { get; set; }

        /// <summary>Begins a transaction on its own connection with the given isolation level.</summary>
        Task<IPostgreSqlTransaction> BeginTransactionAsync(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken cancellationToken = default);

        /// <summary>Runs a parameterized non-query (INSERT/UPDATE/DELETE/DDL) on its own connection.</summary>
        Task<int> ExecuteNonQueryAsync(string sql, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default);

        /// <summary>Runs a parameterized scalar query on its own connection.</summary>
        Task<T?> ExecuteScalarAsync<T>(string sql, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default);

        /// <summary>Streams rows from a parameterized query on its own connection.</summary>
        IAsyncEnumerable<T> QueryAsync<T>(string sql, Func<NpgsqlDataReader, T> map, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default);

        /// <summary>Streams rows, resolving column ordinals once before the row loop.</summary>
        IAsyncEnumerable<T> QueryAsync<T>(string sql, IReadOnlyList<string> columns, Func<NpgsqlDataReader, int[], T> map, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default);

        /// <summary>Returns the first row of a parameterized query on its own connection, or default.</summary>
        Task<T?> QueryFirstOrDefaultAsync<T>(string sql, Func<NpgsqlDataReader, T> map, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default);

        /// <summary>Returns the first row, resolving column ordinals once before the row loop, or default.</summary>
        Task<T?> QueryFirstOrDefaultAsync<T>(string sql, IReadOnlyList<string> columns, Func<NpgsqlDataReader, int[], T> map, IEnumerable<PgParameter> parameters, CancellationToken cancellationToken = default);

        /// <summary>
        /// Quotes one identifier segment so it is case-sensitive and reserved-word safe. Doubles embedded double quotes.
        /// </summary>
        /// <param name="segment">One identifier segment (table, column, schema), never a whole SQL statement.</param>
        /// <returns>The doubly-quoted identifier.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="segment"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="segment"/> is empty.</exception>
        string QuoteIdentifier(string segment);

        /// <summary>Opens a connection and runs <c>SELECT 1</c>; true when the server is reachable.</summary>
        Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default);
    }
}
