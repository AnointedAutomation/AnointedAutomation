// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.ConstraintSolving;

/// <summary>
/// The outcome of a solve, including the best assignment and the search statistics.
/// </summary>
public sealed class SolveResult
{
    /// <summary>
    /// Creates a new solve result.
    /// </summary>
    /// <param name="status">The status of the solve.</param>
    /// <param name="stopReason">The reason the search stopped.</param>
    /// <param name="assignment">The best assignment, or null for Infeasible and Unknown.</param>
    /// <param name="objectiveValue">The objective value of the best assignment, or null when there is no assignment.</param>
    /// <param name="nodesExplored">The number of nodes explored.</param>
    public SolveResult(SolveStatus status, SolveStopReason stopReason, IReadOnlyDictionary<string, long>? assignment, long? objectiveValue, long nodesExplored)
    {
        Status = status;
        StopReason = stopReason;
        Assignment = assignment;
        ObjectiveValue = objectiveValue;
        NodesExplored = nodesExplored;
    }

    /// <summary>
    /// The best assignment, or null for Infeasible and Unknown.
    /// </summary>
    public IReadOnlyDictionary<string, long>? Assignment { get; }

    /// <summary>
    /// The number of nodes explored.
    /// </summary>
    public long NodesExplored { get; }

    /// <summary>
    /// The objective value of the best assignment, or null when there is no assignment.
    /// </summary>
    public long? ObjectiveValue { get; }

    /// <summary>
    /// The status of the solve.
    /// </summary>
    public SolveStatus Status { get; }

    /// <summary>
    /// The reason the search stopped.
    /// </summary>
    public SolveStopReason StopReason { get; }
}
