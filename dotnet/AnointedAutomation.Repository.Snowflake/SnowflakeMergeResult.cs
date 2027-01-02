// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Result of a guarded MERGE.</summary>
public sealed class SnowflakeMergeResult
{
    /// <summary>Creates a merge result.</summary>
    /// <param name="result">MERGE execution result.</param>
    /// <param name="sourceRows">Source rows validated for the merge.</param>
    /// <param name="targetDuplicateCount">Duplicate target key count, zero for a permitted merge.</param>
    /// <param name="mergeSql">Generated MERGE statement.</param>
    public SnowflakeMergeResult(
        SnowflakeExecutionResult result,
        int sourceRows,
        int targetDuplicateCount,
        string mergeSql)
    {
        Result = result;
        SourceRows = sourceRows;
        TargetDuplicateCount = targetDuplicateCount;
        MergeSql = mergeSql;
    }

    /// <summary>Generated MERGE statement.</summary>
    public string MergeSql { get; }

    /// <summary>MERGE query identifier when known.</summary>
    public string? QueryId => Result.QueryId;

    /// <summary>MERGE execution result.</summary>
    public SnowflakeExecutionResult Result { get; }

    /// <summary>Rows affected by the MERGE when known.</summary>
    public int RowsAffected => Result.RowsAffected;

    /// <summary>Source rows validated for the merge.</summary>
    public int SourceRows { get; }

    /// <summary>Whether the MERGE succeeded.</summary>
    public bool Succeeded => Result.Succeeded;

    /// <summary>Duplicate target key count; zero for a permitted merge.</summary>
    public int TargetDuplicateCount { get; }
}
