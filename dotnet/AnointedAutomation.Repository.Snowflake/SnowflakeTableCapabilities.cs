// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Snowflake table kind. Unknown means the kind was not determined.</summary>
public enum SnowflakeTableKind
{
    /// <summary>The kind is unknown and no capability may be claimed.</summary>
    Unknown = 0,

    /// <summary>A standard table with unenforced primary key, unique and foreign key constraints.</summary>
    Standard = 1,

    /// <summary>A hybrid table with enforced constraints and row-level locking.</summary>
    Hybrid = 2
}

/// <summary>Capabilities proven for one table. Unknown claims no capabilities.</summary>
public sealed class SnowflakeTableCapabilities
{
    /// <summary>Creates capabilities for a known or unknown table kind.</summary>
    /// <param name="kind">Table kind; Unknown claims no capabilities.</param>
    public SnowflakeTableCapabilities(SnowflakeTableKind kind)
    {
        Kind = kind;
    }

    /// <summary>Whether unique constraints are enforced by the engine.</summary>
    public bool EnforcedUniqueConstraints => Kind == SnowflakeTableKind.Hybrid;

    /// <summary>Whether the kind was determined rather than left Unknown.</summary>
    public bool IsKnown => Kind != SnowflakeTableKind.Unknown;

    /// <summary>Table kind.</summary>
    public SnowflakeTableKind Kind { get; }

    /// <summary>Whether row-level locks are available.</summary>
    public bool RowLevelLocks => Kind == SnowflakeTableKind.Hybrid;

    /// <summary>Whether TryInsert is supported.</summary>
    public bool TryInsertSupported => Kind == SnowflakeTableKind.Hybrid;

    /// <summary>Detects the table kind from Snowflake metadata instead of trusting a caller.</summary>
    /// <param name="connection">Open connection with access to the table.</param>
    /// <param name="schema">Schema containing the table.</param>
    /// <param name="table">Table name.</param>
    /// <param name="cancellationToken">Cancels the metadata query.</param>
    /// <returns>Capabilities proven by the table metadata.</returns>
    /// <exception cref="InvalidOperationException">Metadata does not report IS_HYBRID.</exception>
    public static async Task<SnowflakeTableCapabilities> DetectAsync(
        DbConnection connection,
        string schema,
        string table,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentException.ThrowIfNullOrWhiteSpace(schema);
        ArgumentException.ThrowIfNullOrWhiteSpace(table);

        string sql = "SELECT IS_HYBRID FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = @schema AND TABLE_NAME = @table";
        List<SnowflakeParameter> parameters = new List<SnowflakeParameter>
        {
            SnowflakeParameter.FromValue("@schema", schema),
            SnowflakeParameter.FromValue("@table", table)
        };

        await using DbCommand command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (SnowflakeParameter parameter in parameters)
        {
            DbParameter dbParameter = command.CreateParameter();
            parameter.ApplyTo(dbParameter);
            command.Parameters.Add(dbParameter);
        }

        object? value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        DBNull? dbNull = value as DBNull;
        if (value == null || dbNull != null)
        {
            throw new InvalidOperationException("Snowflake metadata did not report IS_HYBRID for the table.");
        }

        bool hybrid;
        bool? flag = value as bool?;
        if (flag != null)
        {
            hybrid = flag.Value;
        }
        else
        {
            string? text = value.ToString();
            hybrid = text != null && ParseHybrid(text);
        }

        return new SnowflakeTableCapabilities(hybrid ? SnowflakeTableKind.Hybrid : SnowflakeTableKind.Standard);
    }

    /// <summary>Creates capabilities for a table kind.</summary>
    /// <param name="kind">Table kind.</param>
    /// <returns>Capabilities for the kind.</returns>
    public static SnowflakeTableCapabilities FromKind(SnowflakeTableKind kind)
    {
        return new SnowflakeTableCapabilities(kind);
    }

    private static bool ParseHybrid(string value)
    {
        return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, "yes", StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, "1", StringComparison.Ordinal);
    }
}
// Jesus is King ✝️