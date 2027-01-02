// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

#nullable disable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.Snowflake.Tests;


internal sealed class FakeConnection : DbConnection
{
    private readonly List<FakeCommand> commands = new List<FakeCommand>();

    public FakeConnection(
        string account,
        string database,
        string schema,
        string role,
        string warehouse)
    {
        Account = account;
        Database = database;
        Schema = schema;
        Role = role;
        Warehouse = warehouse;
    }

    public string Account { get; }

    public IReadOnlyList<FakeCommand> Commands => commands;

    public override string ConnectionString { get; set; } = string.Empty;

    public override string Database { get; }

    public override string DataSource => "fake";

    public Func<FakeCommand, FakeCommandResult> Handler { get; set; }

    public string Role { get; }

    public string Schema { get; }

    public override string ServerVersion => "1.0";

    public override ConnectionState State => ConnectionState.Open;

    public string Warehouse { get; }

    public override void ChangeDatabase(string databaseName)
    {
    }

    public override void Close()
    {
    }

    public override void Open()
    {
    }

    public override Task OpenAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel)
    {
        throw new NotSupportedException();
    }

    protected override DbCommand CreateDbCommand()
    {
        var command = new FakeCommand(this);
        commands.Add(command);
        return command;
    }
}

