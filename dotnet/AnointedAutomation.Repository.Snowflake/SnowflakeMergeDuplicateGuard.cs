// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Guards MERGE against duplicate source keys before any DML.</summary>
public static class SnowflakeMergeDuplicateGuard
{
    /// <summary>Returns true when duplicate source keys exist in one enumerable.</summary>
    public static bool HasDuplicateSourceKeys<T>(IEnumerable<T> sourceRows, Func<T, string> keySelector)
    {
        ArgumentNullException.ThrowIfNull(sourceRows);
        ArgumentNullException.ThrowIfNull(keySelector);

        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        return sourceRows.Any(row => !seen.Add(keySelector(row)));
    }

    /// <summary>Returns true when duplicate keys exist across one or more source batches.</summary>
    public static bool HasDuplicateSourceKeys<T>(
        IEnumerable<IEnumerable<T>> sourceBatches,
        Func<T, string> keySelector)
    {
        ArgumentNullException.ThrowIfNull(sourceBatches);
        ArgumentNullException.ThrowIfNull(keySelector);

        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        return sourceBatches.SelectMany(batch => batch).Any(row => !seen.Add(keySelector(row)));
    }

    /// <summary>Throws when duplicate source keys exist in one enumerable.</summary>
    public static void RejectDuplicateSourceKeys<T>(
        IEnumerable<T> sourceRows,
        Func<T, string> keySelector)
    {
        ArgumentNullException.ThrowIfNull(sourceRows);
        ArgumentNullException.ThrowIfNull(keySelector);

        if (HasDuplicateSourceKeys(sourceRows, keySelector))
        {
            throw new InvalidOperationException("Duplicate source key detected; merge rejected before DML.");
        }
    }

    /// <summary>Throws when duplicate keys exist across one or more source batches.</summary>
    public static void RejectDuplicateSourceKeys<T>(
        IEnumerable<IEnumerable<T>> sourceBatches,
        Func<T, string> keySelector)
    {
        ArgumentNullException.ThrowIfNull(sourceBatches);
        ArgumentNullException.ThrowIfNull(keySelector);

        if (HasDuplicateSourceKeys(sourceBatches, keySelector))
        {
            throw new InvalidOperationException(
                "Duplicate source key detected across batches; merge rejected before DML.");
        }
    }
}
// Jesus is King ✝️