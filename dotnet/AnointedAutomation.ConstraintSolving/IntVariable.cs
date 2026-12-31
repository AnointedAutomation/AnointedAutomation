// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.ConstraintSolving;

/// <summary>
/// An integer variable with inclusive lower and upper bounds.
/// </summary>
public sealed class IntVariable
{
    /// <summary>
    /// Creates a new integer variable.
    /// </summary>
    /// <param name="name">The variable name.</param>
    /// <param name="lower">The inclusive lower bound.</param>
    /// <param name="upper">The inclusive upper bound.</param>
    /// <param name="index">The insertion index of the variable in its model.</param>
    public IntVariable(string name, long lower, long upper, int index)
    {
        Name = name;
        Lower = lower;
        Upper = upper;
        Index = index;
    }

    /// <summary>
    /// The inclusive lower bound.
    /// </summary>
    public long Lower { get; }

    /// <summary>
    /// The variable name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// The inclusive upper bound.
    /// </summary>
    public long Upper { get; }

    /// <summary>
    /// The insertion index of the variable in its model.
    /// </summary>
    internal int Index { get; }
}
