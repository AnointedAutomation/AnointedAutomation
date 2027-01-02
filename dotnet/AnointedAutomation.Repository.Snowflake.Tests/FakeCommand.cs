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


internal sealed class FakeCommand : DbCommand
{
    private readonly FakeConnection connection;
    private DbTransaction transaction;

    public FakeCommand(FakeConnection connection)
    {
        this.connection = connection;
    }

    public override string CommandText { get; set; } = string.Empty;

    public override int CommandTimeout { get; set; } = 30;

    public override CommandType CommandType { get; set; } = CommandType.Text;

    public override bool DesignTimeVisible { get; set; }

    public string QueryId { get; set; }

    public FakeCommandResult Result { get; set; } = new FakeCommandResult();

    public override UpdateRowSource UpdatedRowSource { get; set; }

    protected override DbConnection DbConnection
    {
        get => connection;
        set => throw new InvalidOperationException("The fake command is bound to its connection.");
    }

    protected override DbParameterCollection DbParameterCollection { get; } = new FakeParameterCollection();

    protected override DbTransaction DbTransaction
    {
        get => transaction ?? throw new InvalidOperationException("The fake command has no transaction.");
        set => transaction = value;
    }

    public override void Cancel()
    {
    }

    public override int ExecuteNonQuery()
    {
        return ExecuteCoreWithErrors().RowsAffected;
    }

    public override Task<int> ExecuteNonQueryAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(ExecuteCoreWithErrors().RowsAffected);
    }

    public override object ExecuteScalar()
    {
        return ExecuteCoreWithErrors().Scalar;
    }

    public override Task<object> ExecuteScalarAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(ExecuteCoreWithErrors().Scalar);
    }

    public override void Prepare()
    {
    }

    protected override DbParameter CreateDbParameter()
    {
        return new FakeParameter();
    }

    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
    {
        FakeCommandResult result = ExecuteCore();
        if (result.Reader != null)
        {
            return result.Reader;
        }

        if (result.Scalar != null)
        {
            return new FakeDataReader(new[] { new object[] { result.Scalar } });
        }

        return new FakeDataReader(Array.Empty<object[]>());
    }

    private FakeCommandResult ExecuteCore()
    {
        if (connection.Handler != null)
        {
            FakeCommandResult result = connection.Handler(this);
            if (result.QueryId != null)
            {
                QueryId = result.QueryId;
            }

            return result;
        }

        return Result;
    }

    private FakeCommandResult ExecuteCoreWithErrors()
    {
        FakeCommandResult result = ExecuteCore();
        if (result.Error != null)
        {
            throw result.Error;
        }

        return result;
    }
}

