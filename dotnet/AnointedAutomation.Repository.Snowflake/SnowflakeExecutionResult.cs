// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Result of a Snowflake command, including query ID and redacted error accounting.</summary>
public sealed class SnowflakeExecutionResult
{
    /// <summary>Creates an execution result.</summary>
    /// <param name="outcome">Outcome; Unknown is the not-determined value.</param>
    /// <param name="queryId">Optional Snowflake query identifier.</param>
    /// <param name="errorCode">Optional provider error code.</param>
    /// <param name="errorMessage">Optional redacted error message.</param>
    /// <param name="rowsAffected">Rows affected by a successful command.</param>
    /// <param name="tags">Optional job metadata tags.</param>
    public SnowflakeExecutionResult(
        SnowflakeQueryOutcome outcome,
        string? queryId = null,
        string? errorCode = null,
        string? errorMessage = null,
        int rowsAffected = 0,
        IReadOnlyList<string>? tags = null)
    {
        Outcome = outcome;
        QueryId = queryId;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
        RowsAffected = rowsAffected;
        if (tags == null)
        {
            Tags = Array.Empty<string>();
        }
        else
        {
            Tags = tags;
        }
    }

    /// <summary>Provider error code when known.</summary>
    public string? ErrorCode { get; }

    /// <summary>Redacted error message when the command failed.</summary>
    public string? ErrorMessage { get; }

    /// <summary>Outcome of the command.</summary>
    public SnowflakeQueryOutcome Outcome { get; }

    /// <summary>Snowflake query identifier when the driver exposes one.</summary>
    public string? QueryId { get; }

    /// <summary>Rows affected by a successful command.</summary>
    public int RowsAffected { get; }

    /// <summary>Whether the command succeeded.</summary>
    public bool Succeeded => Outcome == SnowflakeQueryOutcome.Succeeded;

    /// <summary>Job metadata tags; never row data.</summary>
    public IReadOnlyList<string> Tags { get; }

    internal Exception? SourceException { get; set; }

    /// <summary>Returns this result or throws a <see cref="SnowflakeQueryException"/> when it failed.</summary>
    /// <returns>This result when it succeeded.</returns>
    /// <exception cref="SnowflakeQueryException">The result did not succeed.</exception>
    public SnowflakeExecutionResult ThrowIfFailed()
    {
        if (Succeeded)
        {
            return this;
        }

        throw new SnowflakeQueryException(this);
    }
}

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