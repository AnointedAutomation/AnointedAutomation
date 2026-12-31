// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.ConstraintSolving;

public sealed class SolverLimits
{
    /// <summary>
    /// Maximum number of search nodes. Must be >= 1.
    /// </summary>
    public long MaxNodes { get; }

    /// <summary>
    /// Maximum duration for the search, or null if no time limit.
    /// </summary>
    public TimeSpan? MaxDuration { get; }

    /// <summary>
    /// Creates a new SolverLimits instance.
    /// </summary>
    /// <param name="maxNodes">Maximum number of search nodes. Must be >= 1.</param>
    /// <param name="maxDuration">Maximum duration for the search, or null if no time limit.</param>
    public SolverLimits(long maxNodes, TimeSpan? maxDuration)
    {
        MaxNodes = maxNodes;
        MaxDuration = maxDuration;
    }
}