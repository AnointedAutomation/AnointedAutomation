// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Status returned by Snowflake query history for a known query ID.</summary>
public sealed class SnowflakeQueryStatus
{
    /// <summary>Creates a query status.</summary>
    /// <param name="queryId">Snowflake query identifier.</param>
    /// <param name="status">Provider status such as SUCCESS or FAILED.</param>
    /// <param name="errorCode">Optional provider error code.</param>
    /// <param name="errorMessage">Optional redacted error message.</param>
    /// <param name="startTime">Optional start time.</param>
    /// <param name="endTime">Optional end time; null while running.</param>
    public SnowflakeQueryStatus(
        string queryId,
        string status,
        string? errorCode,
        string? errorMessage,
        DateTime? startTime,
        DateTime? endTime)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queryId);
        ArgumentException.ThrowIfNullOrWhiteSpace(status);
        QueryId = queryId;
        Status = status;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
        StartTime = startTime;
        EndTime = endTime;
    }

    /// <summary>Query end time when known; null while the query is still running.</summary>
    public DateTime? EndTime { get; }

    /// <summary>Provider error code when known.</summary>
    public string? ErrorCode { get; }

    /// <summary>Redacted error message when known.</summary>
    public string? ErrorMessage { get; }

    /// <summary>Snowflake query identifier.</summary>
    public string QueryId { get; }

    /// <summary>Query start time when known.</summary>
    public DateTime? StartTime { get; }

    /// <summary>Provider status such as SUCCESS or FAILED.</summary>
    public string Status { get; }
}