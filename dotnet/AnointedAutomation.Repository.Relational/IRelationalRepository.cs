// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.Relational;

/// <summary>
/// Provider-neutral repository contract for relational databases using ADO.NET primitives.
/// Implementations delegate to provider-specific command builders and connection management.
/// All methods are bounded and cancellation-aware; callers must observe the declared
/// <see cref="IRelationalCapabilities"/> before relying on any feature.
/// </summary>
public interface IRelationalRepository
{
    /// <summary>
    /// The capabilities this repository instance supports. The caller must observe this
    /// before invoking feature-specific members; unsupported capabilities surface as
    /// <see cref="InvalidOperationException"/> rather than silent misbehaviour.
    /// </summary>
    IRelationalCapabilities Capabilities { get; }

    /// <summary>
    /// Begins a new transaction. The caller must complete or roll back the transaction
    /// before disposing the returned <see cref="DbTransaction"/>. Throws when transactions
    /// are not supported by this provider.
    /// </summary>
    /// <param name="isolationLevel">The isolation level for the transaction.</param>
    /// <param name="cancellationToken">Cancels the transaction start.</param>
    /// <returns>A <see cref="DbTransaction"/> that the caller owns.</returns>
    /// <exception cref="InvalidOperationException">Thrown when transactions are not supported.</exception>
    DbTransaction BeginTransaction(IsolationLevel isolationLevel = IsolationLevel.ReadCommitted, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a non-query SQL statement with the given parameters. The caller owns the
    /// command, transaction and connection. Throws when the SQL text is null or whitespace.
    /// </summary>
    /// <param name="sql">The SQL statement to execute (must not be null or whitespace).</param>
    /// <param name="parameters">Optional parameter binding; each entry is (name, DbType, value).</param>
    /// <param name="timeoutSeconds">Command timeout in seconds; must be positive.</param>
    /// <param name="cancellationToken">Cancels the execution.</param>
    /// <returns>The number of rows affected.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="sql"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="timeoutSeconds"/> is not positive.</exception>
    int ExecuteNonQuery(string sql, int timeoutSeconds = 30, CancellationToken cancellationToken = default, (string name, DbType type, object? value)[]? parameters = null);

    /// <summary>
    /// Executes a query and returns the first result, or the default (<see langword="null"/>) when
    /// no rows match. The mapper consumes the first row in ordinal order. Throws when the SQL
    /// text is null or whitespace, or when the mapper throws.
    /// </summary>
    /// <typeparam name="T">The type to map the result to.</typeparam>
    /// <param name="sql">The SQL query to execute (must not be null or whitespace).</param>
    /// <param name="map">A function that maps a <see cref="DbDataReader"/> to <typeparamref name="T"/>.</param>
    /// <param name="timeoutSeconds">Command timeout in seconds; must be positive.</param>
    /// <param name="cancellationToken">Cancels the execution.</param>
    /// <returns>The mapped result, or <see langword="null"/> when no rows were returned.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="sql"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="timeoutSeconds"/> is not positive.</exception>
    T? ExecuteScalar<T>(string sql, Func<DbDataReader, T> map, int timeoutSeconds = 30, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a query and maps each row through the given mapper. The mapper consumes
    /// fields in ordinal order. The read is bounded by the caller; enumeration disposes the
    /// reader on completion, cancellation, mapper failure or early exit.
    /// </summary>
    /// <typeparam name="T">The type to map each row to.</typeparam>
    /// <param name="sql">The SQL query to execute (must not be null or whitespace).</param>
    /// <param name="map">A function that maps a <see cref="DbDataReader"/> to <typeparamref name="T"/>.</param>
    /// <param name="timeoutSeconds">Command timeout in seconds; must be positive.</param>
    /// <param name="cancellationToken">Cancels the read and execution.</param>
    /// <returns>An <see cref="IAsyncEnumerable{T}"/> that yields mapped rows up to the consumer's bound.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="sql"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="timeoutSeconds"/> is not positive.</exception>
    IAsyncEnumerable<T> StreamAsync<T>(string sql, Func<DbDataReader, T> map, int timeoutSeconds = 30, CancellationToken cancellationToken = default);
}