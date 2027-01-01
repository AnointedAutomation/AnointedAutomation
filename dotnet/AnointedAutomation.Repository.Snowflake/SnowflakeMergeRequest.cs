// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Validated source and target inputs for one guarded MERGE.</summary>
/// <typeparam name="T">Source row type.</typeparam>
public sealed class SnowflakeMergeRequest<T>
{
    /// <summary>Runs an optional full-table target uniqueness audit before DML; off by default because enforced unique constraints already prove it.</summary>
    public bool AuditTargetUniqueness { get; init; }

    /// <summary>Capabilities proven for the target table.</summary>
    public required SnowflakeTableCapabilities Capabilities { get; init; }

    /// <summary>Optional column types for null values; inferred per cell when null.</summary>
    public IReadOnlyList<SnowflakeType>? ColumnTypes { get; init; }

    /// <summary>Command options for the target check and MERGE.</summary>
    public required SnowflakeCommandOptions CommandOptions { get; init; }

    /// <summary>Target key column.</summary>
    public required string KeyColumn { get; init; }

    /// <summary>Selects the business key for a row.</summary>
    public required Func<T, string> KeySelector { get; init; }

    /// <summary>Source rows split by input batch; duplicates are checked across all batches.</summary>
    public required IReadOnlyList<IReadOnlyList<T>> SourceBatches { get; init; }

    /// <summary>Source columns in result order; the key column must be included.</summary>
    public required IReadOnlyList<string> SourceColumns { get; init; }

    /// <summary>Target table name or qualified name.</summary>
    public required string TargetTable { get; init; }

    /// <summary>Selects column values in <see cref="SourceColumns"/> order.</summary>
    public required Func<T, object?[]> Values { get; init; }

    /// <summary>Validates the request without executing any SQL.</summary>
    /// <exception cref="ArgumentException">A required value is empty or inconsistent.</exception>
    public void Validate()
    {
        ValidateTarget();
        ValidateSource();
        ValidateSelectors();
        ValidateColumnTypes();
        ValidateColumns();
    }

    private void ValidateColumns()
    {
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string column in SourceColumns)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(column);
            if (!seen.Add(column))
            {
                throw new ArgumentException("Source columns must be unique.");
            }
        }

        if (!seen.Contains(KeyColumn))
        {
            throw new ArgumentException("The key column must be one of the source columns.");
        }
    }

    private void ValidateColumnTypes()
    {
        if (ColumnTypes != null && ColumnTypes.Count != SourceColumns.Count)
        {
            throw new ArgumentException("ColumnTypes must have one entry per source column.");
        }
    }

    private void ValidateSelectors()
    {
        if (KeySelector == null)
        {
            throw new ArgumentException("A key selector is required.");
        }

        if (Values == null)
        {
            throw new ArgumentException("A values selector is required.");
        }

        if (Capabilities == null)
        {
            throw new ArgumentException("Target capabilities are required.");
        }

        if (CommandOptions == null)
        {
            throw new ArgumentException("Command options are required.");
        }
    }

    private void ValidateSource()
    {
        if (SourceColumns.Count == 0)
        {
            throw new ArgumentException("At least one source column is required.");
        }

        if (SourceBatches.Count == 0)
        {
            throw new ArgumentException("At least one source batch is required.");
        }
    }

    private void ValidateTarget()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(TargetTable);
        ArgumentException.ThrowIfNullOrWhiteSpace(KeyColumn);
    }
}