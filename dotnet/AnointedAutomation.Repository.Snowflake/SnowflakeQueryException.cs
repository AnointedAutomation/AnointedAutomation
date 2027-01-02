// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Exception carrying a <see cref="SnowflakeExecutionResult"/>.</summary>
public sealed class SnowflakeQueryException : Exception
{
    /// <summary>Creates an exception from a failed result.</summary>
    /// <param name="result">Failed result.</param>
    public SnowflakeQueryException(SnowflakeExecutionResult result)
        : base(CreateMessage(result))
    {
        Result = result;
        ErrorCode = result.ErrorCode;
        QueryId = result.QueryId;
    }

    /// <summary>Provider error code when known.</summary>
    public string? ErrorCode { get; }

    /// <summary>Snowflake query identifier when known.</summary>
    public string? QueryId { get; }

    /// <summary>Failed result.</summary>
    public SnowflakeExecutionResult Result { get; }

    private static string CreateMessage(SnowflakeExecutionResult result)
    {
        if (result.ErrorMessage != null)
        {
            return result.ErrorMessage;
        }

        return "Snowflake query did not succeed.";
    }
}
