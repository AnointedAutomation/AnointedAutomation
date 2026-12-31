// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Runtime.CompilerServices;
using System.Threading;

namespace AnointedAutomation.Repository.Relational;

/// <summary>Provider-neutral operations on a caller-owned command.</summary>
public static class RelationalCommand
{
    /// <summary>Bind a single input without modifying the command text or converting its value to SQL.</summary>
    /// <param name="command">The command to add the parameter to.</param>
    /// <param name="name">The parameter name.</param>
    /// <param name="type">The database type of the value.</param>
    /// <param name="value">The value; null is sent as a database null.</param>
    /// <param name="size">The maximum size, when given.</param>
    /// <param name="precision">The numeric precision, when given.</param>
    /// <param name="scale">The numeric scale, when given.</param>
    public static void AddInput(
        this DbCommand command, string name, DbType type, object? value,
        int? size = null, byte? precision = null, byte? scale = null)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (size <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(size));
        }

        if (precision == 0 || scale > precision)
        {
            throw new ArgumentOutOfRangeException(nameof(precision));
        }

        DbParameter input = command.CreateParameter();
        input.ParameterName = name;
        input.Direction = ParameterDirection.Input;
        input.DbType = type;
        input.Value = value == null ? DBNull.Value : value;
        if (size.HasValue)
        {
            input.Size = size.Value;
        }

        if (precision.HasValue)
        {
            input.Precision = precision.Value;
        }

        if (scale.HasValue)
        {
            input.Scale = scale.Value;
        }

        command.Parameters.Add(input);
    }

    /// <summary>Read at most maxRows from the first result. The mapper must consume fields in ordinal order.</summary>
    /// <typeparam name="T">The type each row is mapped to.</typeparam>
    /// <param name="command">The command to execute.</param>
    /// <param name="maxRows">The most rows to return.</param>
    /// <param name="timeoutSeconds">The command timeout in seconds.</param>
    /// <param name="map">Builds a value from the current row.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The mapped rows, read as they are enumerated.</returns>
    public static IAsyncEnumerable<T> StreamAsync<T>(
        this DbCommand command, int maxRows, int timeoutSeconds,
        Func<DbDataReader, T> map, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxRows);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(timeoutSeconds);
        return ReadRowsAsync(command, maxRows, timeoutSeconds, map, cancellationToken);
    }

    /// <summary>Executes the command and yields mapped rows up to the limit.</summary>
    /// <typeparam name="T">The type each row is mapped to.</typeparam>
    /// <param name="command">The command to execute.</param>
    /// <param name="maxRows">The most rows to return.</param>
    /// <param name="timeoutSeconds">The command timeout in seconds.</param>
    /// <param name="map">Builds a value from the current row.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The mapped rows.</returns>
    private static async IAsyncEnumerable<T> ReadRowsAsync<T>(
        DbCommand command, int maxRows, int timeoutSeconds,
        Func<DbDataReader, T> map, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        command.CommandTimeout = timeoutSeconds;
        await using DbDataReader reader = await command.ExecuteReaderAsync(
            CommandBehavior.SequentialAccess | CommandBehavior.SingleResult, cancellationToken).ConfigureAwait(false);
        for (int index = 0; index < maxRows; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                yield break;
            }

            cancellationToken.ThrowIfCancellationRequested();
            yield return map(reader);
        }
    }
}
