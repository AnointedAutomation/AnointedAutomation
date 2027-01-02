// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Repository.Snowflake.Tests;


public class SnowflakeExecutionResultTests
{
    [Fact]
    public void Succeeded_AndTags_Work()
    {
        SnowflakeExecutionResult result = new SnowflakeExecutionResult(
            SnowflakeQueryOutcome.Succeeded,
            queryId: "q2",
            rowsAffected: 3,
            tags: new[] { "job" });
        Assert.True(result.Succeeded);
        Assert.Equal(3, result.RowsAffected);
        Assert.Equal("q2", result.QueryId);
        Assert.Equal("job", result.Tags[0]);
    }

    [Fact]
    public void ThrowIfFailed_ThrowsWithResultMetadata()
    {
        SnowflakeExecutionResult failed = new SnowflakeExecutionResult(
            SnowflakeQueryOutcome.KnownFailed,
            queryId: "q1",
            errorCode: "42000",
            errorMessage: "bad",
            rowsAffected: 0);
        SnowflakeQueryException exception = Assert.Throws<SnowflakeQueryException>(() => failed.ThrowIfFailed());
        Assert.Same(failed, exception.Result);
        Assert.Equal("q1", exception.QueryId);
        Assert.Equal("42000", exception.ErrorCode);
    }
}

