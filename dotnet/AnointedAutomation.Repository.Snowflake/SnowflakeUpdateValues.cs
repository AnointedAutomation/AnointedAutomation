// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.Repository.Snowflake;

/// <summary>Column assignments and their values for one UPDATE.</summary>
public sealed class SnowflakeUpdateValues
{
    /// <summary>Creates update values.</summary>
    /// <param name="assignments">Column names to assign.</param>
    /// <param name="values">Values in the same order as assignments.</param>
    public SnowflakeUpdateValues(IReadOnlyList<string> assignments, IReadOnlyList<object?> values)
    {
        ArgumentNullException.ThrowIfNull(assignments);
        ArgumentNullException.ThrowIfNull(values);
        if (assignments.Count != values.Count)
        {
            throw new ArgumentException("Assignments and values must have the same count.", nameof(values));
        }

        Assignments = assignments;
        Values = values;
    }

    /// <summary>Column names to assign.</summary>
    public IReadOnlyList<string> Assignments { get; }

    /// <summary>Values in the same order as assignments.</summary>
    public IReadOnlyList<object?> Values { get; }
}