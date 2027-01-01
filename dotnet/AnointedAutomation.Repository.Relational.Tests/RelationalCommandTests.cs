// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Moq;
using Moq.Protected;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Repository.Relational.Tests;

/// <summary>Tests for parameter binding and row streaming on database commands.</summary>
public sealed class RelationalCommandTests
{
    /// <summary>Checks that bound values are sent as parameters and never placed in the command text.</summary>
    [Fact]
    public void BindKeepsValuesOutOfText()
    {
        const string sql = "SELECT @label, @amount";
        const string label = "O'Brien'; --";
        Mock<DbCommand> command = new Mock<DbCommand>().SetupAllProperties();
        command.Object.CommandText = sql;
        Mock<DbParameterCollection> inputs = new Mock<DbParameterCollection>();
        command.Protected().SetupGet<DbParameterCollection>("DbParameterCollection").Returns(inputs.Object);
        DbParameter text = new Mock<DbParameter>().SetupAllProperties().Object;
        DbParameter amount = new Mock<DbParameter>().SetupAllProperties().Object;
        command.Protected().SetupSequence<DbParameter>("CreateDbParameter").Returns(text).Returns(amount);

        command.Object.AddInput("@label", DbType.String, label, size: 32);
        command.Object.AddInput("@amount", DbType.Decimal, null, precision: 18, scale: 4);

        Assert.Equal(sql, command.Object.CommandText);
        inputs.Verify(p => p.Add(text), Times.Once);
        inputs.Verify(p => p.Add(amount), Times.Once);
        Assert.Equal(label, text.Value);
        Assert.Equal(32, text.Size);
        Assert.Equal("@amount", amount.ParameterName);
        Assert.Equal(DbType.Decimal, amount.DbType);
        Assert.Equal(18, amount.Precision);
        Assert.Equal(4, amount.Scale);
        Assert.Same(DBNull.Value, amount.Value);
    }

    /// <summary>Checks that invalid parameter settings are rejected before any parameter is created.</summary>
    [Fact]
    public void BindRejectsInvalidMetadataBeforeCreatingInputs()
    {
        DbCommand command = new Mock<DbCommand>(MockBehavior.Strict).Object;
        Assert.Throws<ArgumentException>(() => command.AddInput(" ", DbType.String, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => command.AddInput("@text", DbType.String, null, size: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => command.AddInput("@n", DbType.Decimal, 1M, precision: 2, scale: 3));
    }

    /// <summary>Checks that a non-positive row limit or timeout is rejected before the command runs.</summary>
    /// <param name="limit">The row limit.</param>
    /// <param name="timeout">The timeout in seconds.</param>
    [Theory]
    [InlineData(0, 10)]
    [InlineData(10, 0)]
    [InlineData(-1, 10)]
    public void InvalidBoundsFailBeforeExecution(int limit, int timeout)
    {
        DbCommand command = new Mock<DbCommand>(MockBehavior.Strict).Object;
        Assert.Throws<ArgumentOutOfRangeException>(() => command.StreamAsync(limit, timeout, row => row.FieldCount));
    }

    /// <summary>Checks that an already cancelled token stops the stream before the command runs.</summary>
    [Fact]
    public async Task StreamCancelsBeforeOpening()
    {
        DbCommand command = new Mock<DbCommand>(MockBehavior.Strict).Object;
        CancellationToken token = new CancellationToken(true);
        await using IAsyncEnumerator<int> rows = command.StreamAsync(1, 10, row => row.FieldCount).GetAsyncEnumerator(token);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => rows.MoveNextAsync().AsTask());
    }

    /// <summary>Checks that cancelling between rows ends the stream.</summary>
    [Fact]
    public async Task StreamCancelsBetweenRows()
    {
        using CancellationTokenSource stop = new CancellationTokenSource();
        Mock<DbDataReader> reader = new Mock<DbDataReader>();
        DbCommand command = CreateCommand(reader, stop.Token);
        await using IAsyncEnumerator<int> rows = command.StreamAsync(2, 10, row => row.GetInt32(0), stop.Token).GetAsyncEnumerator();
        Assert.True(await rows.MoveNextAsync());
        await stop.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => rows.MoveNextAsync().AsTask());
        reader.Verify(r => r.ReadAsync(stop.Token), Times.Once);
        reader.Verify(r => r.DisposeAsync(), Times.Once);
    }

    /// <summary>Checks that the reader is disposed when the row limit is reached or the caller stops early.</summary>
    /// <param name="limit">The row limit.</param>
    /// <param name="requested">How many rows the caller reads.</param>
    [Theory]
    [InlineData(2, 2)]
    [InlineData(5, 1)]
    public async Task StreamDisposesAtLimitOrEarlyExit(int limit, int requested)
    {
        Mock<DbDataReader> reader = new Mock<DbDataReader>();
        DbCommand command = CreateCommand(reader, CancellationToken.None);
        int count = 0;
        await foreach (int value in command.StreamAsync(limit, 15, row => row.GetInt32(0)))
        {
            Assert.Equal(42, value);
            if (++count == requested && requested < limit)
            {
                break;
            }
        }

        Assert.Equal(requested, count);
        Assert.Equal(15, command.CommandTimeout);
        reader.Verify(r => r.ReadAsync(CancellationToken.None), Times.Exactly(requested));
        reader.Verify(r => r.DisposeAsync(), Times.Once);
    }

    /// <summary>Checks that the reader is disposed when the row mapper throws.</summary>
    [Fact]
    public async Task StreamDisposesOnMapperFailure()
    {
        Mock<DbDataReader> reader = new Mock<DbDataReader>();
        DbCommand command = CreateCommand(reader, CancellationToken.None);
        reader.Setup(r => r.GetInt32(0)).Throws<InvalidCastException>();
        await using IAsyncEnumerator<int> rows = command.StreamAsync(1, 10, row => row.GetInt32(0)).GetAsyncEnumerator();
        await Assert.ThrowsAsync<InvalidCastException>(() => rows.MoveNextAsync().AsTask());
        reader.Verify(r => r.DisposeAsync(), Times.Once);
    }

    /// <summary>Checks that the stream ends when the result has no more rows.</summary>
    [Fact]
    public async Task StreamStopsAtEndOfResult()
    {
        Mock<DbDataReader> reader = new Mock<DbDataReader>();
        DbCommand command = CreateCommand(reader, CancellationToken.None);
        reader.Setup(r => r.ReadAsync(CancellationToken.None)).ReturnsAsync(false);
        await using IAsyncEnumerator<int> rows = command.StreamAsync(3, 10, row => row.GetInt32(0)).GetAsyncEnumerator();
        Assert.False(await rows.MoveNextAsync());
        reader.Verify(r => r.GetInt32(0), Times.Never);
        reader.Verify(r => r.DisposeAsync(), Times.Once);
    }

    /// <summary>Creates a mock command whose reader keeps returning rows.</summary>
    /// <param name="reader">The reader mock to set up.</param>
    /// <param name="token">The token the command expects.</param>
    /// <returns>The command.</returns>
    private static DbCommand CreateCommand(Mock<DbDataReader> reader, CancellationToken token)
    {
        Mock<DbCommand> command = new Mock<DbCommand>().SetupAllProperties();
        command.Protected().Setup<Task<DbDataReader>>("ExecuteDbDataReaderAsync",
            CommandBehavior.SequentialAccess | CommandBehavior.SingleResult, token).ReturnsAsync(reader.Object);
        reader.Setup(r => r.ReadAsync(token)).ReturnsAsync(true);
        reader.Setup(r => r.GetInt32(0)).Returns(42);
        return command.Object;
    }
}
