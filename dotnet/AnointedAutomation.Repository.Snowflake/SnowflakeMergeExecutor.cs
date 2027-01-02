// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Executes one MERGE after source and target uniqueness checks.</summary>
/// <typeparam name="T">Source row type.</typeparam>
public sealed class SnowflakeMergeExecutor<T>
{
    /// <summary>Creates a merge executor.</summary>
    /// <param name="session">Scoped session used for pre-checks and metadata.</param>
    /// <param name="merge">Executes the generated MERGE; the production delegate runs the SQL on Snowflake.</param>
    public SnowflakeMergeExecutor(SnowflakeSession session, SnowflakeMergeDelegate<T> merge)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(merge);
        Session = session;
        Merge = merge;
    }

    /// <summary>Session used for pre-checks.</summary>
    public SnowflakeSession Session { get; }

    private SnowflakeMergeDelegate<T> Merge { get; }

    /// <summary>Validates uniqueness and executes one MERGE.</summary>
    /// <param name="request">Merge request.</param>
    /// <param name="cancellationToken">Cancels validation and the MERGE.</param>
    /// <returns>Merge result with the execution outcome and query ID.</returns>
    /// <exception cref="SnowflakeMergeCapabilityException">The target does not prove enforced uniqueness.</exception>
    /// <exception cref="SnowflakeMergeTargetDuplicateException">The target already contains duplicate keys.</exception>
    /// <exception cref="InvalidOperationException">Source values are inconsistent or source keys duplicate.</exception>
    public async Task<SnowflakeMergeResult> MergeAsync(
        SnowflakeMergeRequest<T> request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        request.Validate();
        if (!request.Capabilities.IsKnown || !request.Capabilities.EnforcedUniqueConstraints)
        {
            throw new SnowflakeMergeCapabilityException(
                "Merge requires a target whose metadata proves enforced unique constraints (hybrid table); "
                + $"the detected kind is {request.Capabilities.Kind}.");
        }

        if (SnowflakeMergeDuplicateGuard.HasDuplicateSourceKeys(request.SourceBatches, request.KeySelector))
        {
            throw new InvalidOperationException(
                "Duplicate source key detected; merge rejected before DML.");
        }

        List<T> rows = new List<T>();
        foreach (IReadOnlyList<T> batch in request.SourceBatches)
        {
            rows.AddRange(batch);
        }

        List<object?[]> values = new List<object?[]>(rows.Count);
        foreach (T row in rows)
        {
            object?[] rowValues = request.Values(row);
            if (rowValues.Length != request.SourceColumns.Count)
            {
                throw new InvalidOperationException(
                    "The values selector returned a different number of values than source columns.");
            }

            values.Add(rowValues);
        }

        string target = SnowflakeIdentifier.QuoteQualified(request.TargetTable);
        string key = SnowflakeIdentifier.Quote(request.KeyColumn);
        int duplicateTargets = 0;
        if (request.AuditTargetUniqueness)
        {
            string countSql = string.Format(
                CultureInfo.InvariantCulture,
                "SELECT COUNT(*) FROM (SELECT {0} FROM {1} GROUP BY {0} HAVING COUNT(*) > 1) AS duplicates",
                key,
                target);
            duplicateTargets = await Session.ExecuteScalarAsync<int>(
                countSql,
                Array.Empty<SnowflakeParameter>(),
                request.CommandOptions,
                cancellationToken).ConfigureAwait(false);
            if (duplicateTargets > 0)
            {
                throw new SnowflakeMergeTargetDuplicateException(
                    "Target contains duplicate keys; merge rejected before DML.");
            }
        }

        string mergeSql = BuildMergeSql(request, values);
        List<SnowflakeParameter> parameters = BuildParameters(request, values);
        SnowflakeExecutionResult result = await Merge(
            request,
            mergeSql,
            parameters,
            cancellationToken).ConfigureAwait(false);
        return new SnowflakeMergeResult(result, values.Count, duplicateTargets, mergeSql);
    }

    private static string BuildMergeSql(SnowflakeMergeRequest<T> request, IReadOnlyList<object?[]> values)
    {
        string target = SnowflakeIdentifier.QuoteQualified(request.TargetTable);
        string key = SnowflakeIdentifier.Quote(request.KeyColumn);
        List<string> columns = new List<string>(request.SourceColumns.Count);
        foreach (string column in request.SourceColumns)
        {
            columns.Add(SnowflakeIdentifier.Quote(column));
        }

        List<string> updateAssignments = new List<string>();
        List<string> insertSources = new List<string>();
        foreach (string column in columns)
        {
            insertSources.Add("src." + column);
            if (!string.Equals(column, key, StringComparison.Ordinal))
            {
                updateAssignments.Add(column + " = src." + column);
            }
        }

        StringBuilder sql = new StringBuilder();
        sql.Append("MERGE INTO ").Append(target).Append(" AS tgt USING (");
        for (int rowIndex = 0; rowIndex < values.Count; rowIndex++)
        {
            if (rowIndex > 0)
            {
                sql.Append(" UNION ALL ");
            }

            sql.Append("SELECT");
            for (int columnIndex = 0; columnIndex < columns.Count; columnIndex++)
            {
                string name = "@snowflake_merge_r"
                    + rowIndex.ToString(CultureInfo.InvariantCulture)
                    + "_c"
                    + columnIndex.ToString(CultureInfo.InvariantCulture);
                sql.Append(columnIndex == 0 ? " " : ", ");
                sql.Append(name).Append(" AS ").Append(columns[columnIndex]);
            }
        }

        sql.Append(") AS src ON tgt.").Append(key).Append(" = src.").Append(key);
        if (updateAssignments.Count > 0)
        {
            sql.Append(" WHEN MATCHED THEN UPDATE SET ").Append(string.Join(", ", updateAssignments));
        }

        sql.Append(" WHEN NOT MATCHED THEN INSERT (")
            .Append(string.Join(", ", columns))
            .Append(") VALUES (")
            .Append(string.Join(", ", insertSources))
            .Append(");");
        return sql.ToString();
    }

    private static List<SnowflakeParameter> BuildParameters(
        SnowflakeMergeRequest<T> request,
        IReadOnlyList<object?[]> values)
    {
        List<SnowflakeParameter> parameters = new List<SnowflakeParameter>(
            values.Count * request.SourceColumns.Count);
        for (int rowIndex = 0; rowIndex < values.Count; rowIndex++)
        {
            for (int columnIndex = 0; columnIndex < request.SourceColumns.Count; columnIndex++)
            {
                SnowflakeType? type = request.ColumnTypes == null
                    ? null
                    : request.ColumnTypes[columnIndex];
                string name = "@snowflake_merge_r"
                    + rowIndex.ToString(CultureInfo.InvariantCulture)
                    + "_c"
                    + columnIndex.ToString(CultureInfo.InvariantCulture);
                parameters.Add(SnowflakeParameter.FromValue(name, values[rowIndex][columnIndex], type));
            }
        }

        return parameters;
    }
}

/// <summary>Executes generated MERGE SQL. The production delegate runs it on Snowflake.</summary>
/// <typeparam name="T">Source row type.</typeparam>
public delegate Task<SnowflakeExecutionResult> SnowflakeMergeDelegate<T>(
    SnowflakeMergeRequest<T> request,
    string mergeSql,
    IReadOnlyList<SnowflakeParameter> parameters,
    CancellationToken cancellationToken);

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

/// <summary>Thrown when the target does not prove enforced unique constraints.</summary>
public sealed class SnowflakeMergeCapabilityException : InvalidOperationException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="message">Message describing the capability refusal.</param>
    public SnowflakeMergeCapabilityException(string message)
        : base(message)
    {
    }
}

/// <summary>Thrown when the target already contains duplicate keys.</summary>
public sealed class SnowflakeMergeTargetDuplicateException : InvalidOperationException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="message">Message describing the target duplicates.</param>
    public SnowflakeMergeTargetDuplicateException(string message)
        : base(message)
    {
    }
}