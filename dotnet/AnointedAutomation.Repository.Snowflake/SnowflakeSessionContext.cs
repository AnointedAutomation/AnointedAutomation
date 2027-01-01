// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Scoped account, database, schema, role and warehouse context.</summary>
public sealed class SnowflakeSessionContext
{
    /// <summary>Creates a scoped session context.</summary>
    /// <param name="account">Snowflake account locator.</param>
    /// <param name="database">Database to use.</param>
    /// <param name="schema">Schema to use.</param>
    /// <param name="role">Role to use.</param>
    /// <param name="warehouse">Warehouse to use.</param>
    public SnowflakeSessionContext(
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

    /// <summary>Snowflake account locator.</summary>
    public string Account { get; }

    /// <summary>Database to use.</summary>
    public string Database { get; }

    /// <summary>Role to use.</summary>
    public string Role { get; }

    /// <summary>Schema to use.</summary>
    public string Schema { get; }

    /// <summary>Warehouse to use.</summary>
    public string Warehouse { get; }
}