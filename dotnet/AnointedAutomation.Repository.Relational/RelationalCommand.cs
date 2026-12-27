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
