// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Session metadata returned by the current Snowflake session.</summary>
public sealed class SnowflakeSessionInfo
{
    /// <summary>Creates session metadata.</summary>
    /// <param name="account">Current account.</param>
    /// <param name="database">Current database.</param>
    /// <param name="schema">Current schema.</param>
    /// <param name="role">Current role.</param>
    /// <param name="warehouse">Current warehouse.</param>
    public SnowflakeSessionInfo(
        string account,
        string database,
        string schema,
        string role,
        string warehouse)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(account);
        ArgumentException.ThrowIfNullOrWhiteSpace(database);
        ArgumentException.ThrowIfNullOrWhiteSpace(schema);
        ArgumentException.ThrowIfNullOrWhiteSpace(role);
        ArgumentException.ThrowIfNullOrWhiteSpace(warehouse);

        Account = account;
        Database = database;
        Schema = schema;
        Role = role;
        Warehouse = warehouse;
    }

    /// <summary>Current account.</summary>
    public string Account { get; }

    /// <summary>Current database.</summary>
    public string Database { get; }

    /// <summary>Current role.</summary>
    public string Role { get; }

    /// <summary>Current schema.</summary>
    public string Schema { get; }

    /// <summary>Current warehouse.</summary>
    public string Warehouse { get; }
}