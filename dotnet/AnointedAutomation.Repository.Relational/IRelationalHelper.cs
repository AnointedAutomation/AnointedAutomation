// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.Relational;

/// <summary>
/// Provider-neutral helper for relational database connections, raw SQL execution and
/// transaction management. Implementations are independent of EF and of any specific ADO.NET
/// provider; they rely on <see cref="RelationalCapability"/> flags to advertise what the
/// underlying database supports.
/// </summary>
public interface IRelationalHelper
{
    /// <summary>
    /// The <see cref="RelationalCapability"/> set supported by this helper. The caller must
    /// observe these capabilities before relying on feature-specific members.
    /// </summary>
    IRelationalCapabilities Capabilities { get; }

    /// <summary>
    /// Creates a <see cref="DbCommand"/> ready for parameter binding. The caller owns the
    /// command and must dispose it. The connection must already be open or the command will
    /// fail at execution time. Throws when the connection is in an invalid state.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when the connection state is invalid.</exception>
    DbCommand CreateCommand();

    /// <summary>
    /// Executes a non-query SQL statement with the given parameters. The caller owns the
    /// command, transaction and connection. Throws when the SQL text is null or whitespace.
    /// </summary>
    /// <param name="sql">The SQL statement to execute (must not be null or whitespace).</param>
    /// <param name="parameters">Optional parameter binding; each entry is (name, DbType, value).</param>
    /// <param name="timeoutSeconds">Command timeout in seconds; must be positive.</param>
    /// <returns>The number of rows affected.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="sql"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="timeoutSeconds"/> is not positive.</exception>
    int ExecuteNonQuery(string sql, int timeoutSeconds = 30, (string name, DbType type, object? value)[]? parameters = null);

    /// <summary>
    /// Executes a non-query SQL statement in the context of a transaction. The transaction
    /// must already be active on the connection. Throws when the SQL text is null or
    /// whitespace, or when the transaction is in an invalid state.
    /// </summary>
    /// <param name="sql">The SQL statement to execute (must not be null or whitespace).</param>
    /// <param name="parameters">Optional parameter binding.</param>
    /// <param name="timeoutSeconds">Command timeout in seconds; must be positive.</param>
    /// <returns>The number of rows affected.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="sql"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="timeoutSeconds"/> is not positive.</exception>
    int ExecuteNonQueryInTransaction(string sql, int timeoutSeconds = 30, (string name, DbType type, object? value)[]? parameters = null);

    /// <summary>
    /// Executes a query and returns the first result, or the default (<see langword="null"/>) when
    /// no rows match. The mapper consumes the first row in ordinal order. Throws when the SQL
    /// text is null or whitespace, or when the mapper throws.
    /// </summary>
    /// <typeparam name="T">The type to map the result to.</typeparam>
    /// <param name="sql">The SQL query to execute (must not be null or whitespace).</param>
    /// <param name="map">A function that maps a <see cref="DbDataReader"/> to <typeparamref name="T"/>.</param>
    /// <param name="timeoutSeconds">Command timeout in seconds; must be positive.</param>
    /// <returns>The mapped result, or <see langword="null"/> when no rows were returned.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="sql"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="timeoutSeconds"/> is not positive.</exception>
    T? ExecuteScalar<T>(string sql, Func<DbDataReader, T> map, int timeoutSeconds = 30);

    /// <summary>
    /// Executes a query and maps each row through the given mapper. The mapper consumes
    /// fields in ordinal order. The read is bounded by the caller; enumeration disposes the
    /// reader on completion, cancellation, mapper failure or early exit. Throws when the SQL
    /// text is null or whitespace.
    /// </summary>
    /// <typeparam name="T">The type to map each row to.</typeparam>
    /// <param name="sql">The SQL query to execute (must not be null or whitespace).</param>
    /// <param name="map">A function that maps a <see cref="DbDataReader"/> to <typeparamref name="T"/>.</param>
    /// <param name="timeoutSeconds">Command timeout in seconds; must be positive.</param>
    /// <returns>An <see cref="IAsyncEnumerable{T}"/> that yields mapped rows up to the consumer's bound.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="sql"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="timeoutSeconds"/> is not positive.</exception>
    IAsyncEnumerable<T> StreamAsync<T>(string sql, Func<DbDataReader, T> map, int timeoutSeconds = 30);
}