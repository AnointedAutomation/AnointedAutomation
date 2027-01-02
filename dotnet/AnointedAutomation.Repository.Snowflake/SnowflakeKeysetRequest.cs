// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Keyset page request for a SELECT without WHERE, ORDER BY or LIMIT.</summary>
public sealed class SnowflakeKeysetRequest
{
    /// <summary>Creates a keyset request.</summary>
    /// <param name="sql">SELECT without WHERE, ORDER BY or LIMIT.</param>
    /// <param name="parameters">Parameters for the SELECT.</param>
    /// <param name="orderBy">Trusted ORDER BY expression, for example "ID ASC".</param>
    /// <param name="keysetColumn">Column used as the cursor; it is quoted.</param>
    /// <param name="after">Cursor value, or null for the first page.</param>
    /// <param name="maxRows">Maximum rows for the page; must be positive.</param>
    /// <param name="options">Optional command options.</param>
    public SnowflakeKeysetRequest(
        string sql,
        IEnumerable<SnowflakeParameter> parameters,
        string orderBy,
        string keysetColumn,
        object? after,
        int maxRows,
        SnowflakeCommandOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);
        ArgumentException.ThrowIfNullOrWhiteSpace(orderBy);
        ArgumentException.ThrowIfNullOrWhiteSpace(keysetColumn);
        if (maxRows <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxRows));
        }

        Sql = sql;
        Parameters = parameters;
        OrderBy = orderBy;
        KeysetColumn = keysetColumn;
        After = after;
        MaxRows = maxRows;
        Options = options;
    }

    /// <summary>Cursor value, or null for the first page.</summary>
    public object? After { get; }

    /// <summary>Column used as the cursor.</summary>
    public string KeysetColumn { get; }

    /// <summary>Maximum rows for the page.</summary>
    public int MaxRows { get; }

    /// <summary>Optional command options.</summary>
    public SnowflakeCommandOptions? Options { get; }

    /// <summary>Trusted ORDER BY expression.</summary>
    public string OrderBy { get; }

    /// <summary>Parameters for the SELECT.</summary>
    public IEnumerable<SnowflakeParameter> Parameters { get; }

    /// <summary>SELECT without WHERE, ORDER BY or LIMIT.</summary>
    public string Sql { get; }
}