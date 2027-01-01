// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.ConstraintSolving;

/// <summary>
/// The resource limits for a solve.
/// </summary>
public sealed class SolverLimits
{
    /// <summary>
    /// Creates a new set of solver limits.
    /// </summary>
    /// <param name="maxNodes">The maximum number of search nodes.</param>
    /// <param name="maxDuration">The maximum duration, or null for no time limit.</param>
    public SolverLimits(long maxNodes, TimeSpan? maxDuration)
    {
        MaxNodes = maxNodes;
        MaxDuration = maxDuration;
    }

    /// <summary>
    /// The maximum duration, or null for no time limit.
    /// </summary>
    public TimeSpan? MaxDuration { get; }

    /// <summary>
    /// The maximum number of search nodes.
    /// </summary>
    public long MaxNodes { get; }
}
